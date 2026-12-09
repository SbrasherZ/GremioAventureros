"""Uncommon light leather set "del Halcon de Alba", MAN: the woman's Halcon (cuero_juegos.py) remade for his body, less fan service and
firmer than hers (author's line for men's sets): a closed two-tone jerkin of honey leather with gold piping instead of her corset with
cups, full linen sleeves instead of her bishop sleeve, trousers of the navy cloth instead of brief and stockings, no skirt; the feather
motif stays (feather-cut pauldron lames, bracer and boot cuff, thigh pad, feather tail or hip flaps). Same materials and maps as hers
(cuero_halcon_*: Unity's ArmourImport already has their rows).

Web references looked at before modelling (2026-12-09): ranger LARP sets (torso jerkin, layered stitched shoulder of several panels,
bracers, tassets): andracor.com/en/p/armor-set-ranger--302646, darkknightarmoury.com/product/ranger-leather-armour-complete-set-brown,
epicarmoury.com/products/3059-ranger-armour-complete-set, artisansdazure.com/blogs/portfolio/karnov-the-scout; riveted leather
brigandine of a bird of prey: m.armstreet.com/store/armor/leather-brigandine-armor-bird-of-prey; archer kit with arm and finger guards:
darkknightarmoury.com/product/robert-medieval-archer-outfit.

    blender -b --factory-startup --threads 2 --python cuero_halcon_m.py -- [rapido] [sin_hojas] [sin_exportar]
        default        build every variant, save salida/Armaduras/cuero_halcon_m.blend (+ _base with seed 0 alone, for calidad.py),
                       tiles, export the 8 seeds
        rapido         seed 0 without keys nor lightening, five tiles (to iterate)
        solo_hojas     the tiles from the saved kit; solo_exportar: only the FBX (and maps)
    python cuero_halcon_m.py hojas     (Pillow: the gallery sheets from the tiles)

Seeds keep the leather, the cloth and the gold; they change the cut: collar (closed or V), pauldron (right, both or none), gold
wings or brigandine rivets, gloves (one bracer and one glove, or two gloves with plates), hip (thigh pad, feather tail at the back or
feathered hip flaps) and boots (feather cuff or strapped with a turned-down cuff). FBX: cuero_{pecho,guantes,piernas,botas}_halcon_s<k>_m
into salida/Armaduras (not into Unity).
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_cuero_halcon_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "cuero_hombre")
KIT = os.path.join(OUT, "cuero_halcon_m.blend")
KIT_BASE = os.path.join(OUT, "cuero_halcon_m_base.blend")      # seed 0 alone: calidad.py counts crossings between variants as faults
MAPS = os.path.join(OUT, "cuero_halcon_m", "texturas")
HEIGHT = 1.80
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY, SETNAME = "PocoComun", "del Halcon de Alba"       # DECISIONES 2026-12-01: the Halcon is the Uncommon set
SSET = "halcon"

# ------------------------------------------------------------------ his cut (hers in cuero_juegos.HALCON); bust heights over his crotch
NECKS = dict(alto=(1.30, 1.45, 0.040), v=(1.06, 1.36, 0.050))   # vest V: starts, reaches the half width at, half width (m)
NAPE = 0.062                # m: the jerkin's back neck hole
JERKIN_EASE = 0.0056        # m: 2 mm over hers, the shirt's collar rose through the neckline at the V
JERKIN_ARM = 0.35           # arm weight where the jerkin's armhole runs (the man's Common jerkin)
JERKIN_OVER_BELT = 0.003    # m: the jerkin's hem stops this far over the belt's top edge (the buckle stays out of it)
SHIRT_LOW = 0.95            # bust heights: the linen under the jerkin starts here (under every neckline)
SHIRT_COLLAR = 0.032        # m over the neck's base: the shirt's stand collar (0.020 left 3 cm2 of throat bare)
SLEEVES = (0.80, 0.80)      # forearm share where the sleeves end, left and right (under every glove and bracer)
STUD_ROWS = (0.058, 0.098)  # m from the centre: two columns of gold rivets each side (brigandine)
STUD_N = 7                  # rivets per column
PAULDRON = dict(r=0.040, drop=0.034, lens=(0.180, 0.140, 0.100, 0.055), zig=(8, 0.048, "pluma"), ease=0.012, step=0.005, rachis=True, studs=3)
PAULDRON_PAIR = dict(PAULDRON, lens=(0.150, 0.105, 0.060), zig=(7, 0.042, "pluma"))
TROUSERS = dict(top=0.160, in_=-0.62, out=-0.62)     # m over the crotch: waist; leg line (inside the boot)
WAIST_TUCK = 0.0028         # m less over the belt, under the jerkin (3.6 mm): at 5 mm the navy came through its side seam
HIP_ROOM = 0.0070           # m more over the front hip crease (under and just below the belt)
EASE_TROUSERS = 0.0050      # (4.0 at 12k tris left 1500 mm2 of thigh skin at the hip crease in guard and step)
PAD = (0.700, 0.790)        # her thigh pad's heights, carried to his leg by comunes.leg_z
FLAP = dict(t=1.50, half=0.70, bot=-0.165, round=0.050, zig=(3, 0.034), ease=0.0072)   # feathered hip flaps (cl.cut_flap's frame)
TAIL_HEM = (0.300, 0.220)   # m under his crotch: the two feather layers' hems (hers 0.366, 0.266)
BOOT_TOP = 0.52             # her heights, carried by leg_z: boot top under the knee (hers 0.67 over it read as her cut)
CUFF = (0.430, 0.523)
BOOT_MATS = (3, 0)          # dark leather, honey trim: honey shafts read as bare legs from afar
BRACER_TOP = -0.32          # forearm lengths over the elbow: under the pauldron's lowest lame (-0.16 left linen teeth between them)
BRACER_EASE = 0.0076        # m: over the sleeve's elbow folds (at the glove's 4.6 mm the linen came through in patches)
EASE_BOOT = 0.0090          # m: over the trousers (4 mm); 4.5 and 7.5 mm let the navy show through the shaft at the knee
STRAPPED = dict(top=0.36, tab=0.045, straps=(0.25, 0.14), cuff=0.05)    # mid-calf: another silhouette from the feather boot
TRIS = dict(chest=24000, chest2=28000, arms=9000, legs=16000, tail=19000, flaps=18000, feet=9000)

CHESTS = {"alto_pluma": dict(neck="alto", pauldron="der", gold="alas"),
          "v_remaches": dict(neck="v", pauldron=None, gold="remaches"),
          "alto_dos": dict(neck="alto", pauldron="dos", gold="remaches")}
ARMS = ("asim", "par")
LEGS = ("lisa", "cola", "faldones")
FEET = ("pluma", "correas")
LOOKS = (("alto_pluma", "asim", "lisa", "pluma"), ("v_remaches", "par", "cola", "correas"),
         ("alto_dos", "asim", "faldones", "correas"), ("alto_pluma", "par", "faldones", "pluma"),
         ("v_remaches", "asim", "lisa", "pluma"), ("alto_dos", "par", "cola", "pluma"),
         ("v_remaches", "par", "faldones", "correas"), ("alto_pluma", "asim", "cola", "correas"))
LABELS_ES = dict(alto_pluma="cuello alto, hombrera", v_remaches="en V, remaches", alto_dos="cuello alto, 2 hombreras",
                 asim="brazal + guante", par="2 guantes", lisa="musera", cola="cola de plumas", faldones="faldones",
                 pluma="bota de plumas", correas="bota de correas")


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    return "s%d: %s / %s / %s / %s" % (c["k"], LABELS_ES[c["chest"]], LABELS_ES[c["arms"]], LABELS_ES[c["legs"]], LABELS_ES[c["feet"]])


# ------------------------------------------------------------------ builders (cuero_juegos machinery on his body)

def cut_flap_feathers(C, S):
    """cl.cut_flap with its round bottom cut in feathers: a leather flap over the hip side and the outer thigh, from under the belt."""
    import cuero_juegos as cj

    def d(P, w):
        M = C.M
        a, h = np.abs(P[:, 0]), P[:, 2] - M["crotch"]
        t = np.arctan2(a, -P[:, 1] - M["hipf"])
        u = (t - S["t"]) / S["half"]
        n, amp = S["zig"]
        bot = S["bot"] + S["round"] * u * u + amp * (1 - cj.tooth((u + 1) / 2 * n, "pluma"))
        dd = np.minimum((1 - np.abs(u)) * S["half"] * 0.13, S["top"] - h)
        dd = np.minimum(dd, a - 0.075)
        dd = np.minimum(dd, h - bot)
        return np.minimum(dd, (0.5 - w("arm")) * 0.06)
    return d


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin, body, rig = ctx.C, ctx.skin, ctx.body, ctx.rig
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    belt_top = cj.BELT_H + cj.BELT_W / 2
    bot = (belt_top + JERKIN_OVER_BELT) / nH
    v = NECKS[cfg["neck"]]
    shirt = cj.shirt_layer(C, skin, NP, dict(bot=SHIRT_LOW, front=SHIRT_LOW, collar=SHIRT_COLLAR), 0.0035)
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=SLEEVES, arm=cj.SLEEVE_ARM)), cj.EASE_SLEEVE, NP, trim=0, mats=(4, 4),
                       extra=cj.sleeve_creases(C, SLEEVES))
    studs = ()
    if cfg["gold"] == "remaches":
        studs = tuple((u, x) for x in STUD_ROWS for u in np.linspace(bot + 0.10, v[0] - 0.08, STUD_N))
    spec = dict(name="x", cut=("vest", dict(v=v, nape=NAPE, bot=bot, arm=JERKIN_ARM)), seams=dict(princess=True, side=True),
                side_panel=True, ease=JERKIN_EASE, trim=0, studs=studs, front_straps=())
    cors, decos = cj.corset(C, skin, NP, spec)
    cj.keep_mat(cors[0], lambda c, d: np.zeros(len(c), bool), 0)
    decos.append(cj.edging(cors[0], 0.0050, 1))
    D = decos[0]
    top = v[0] - 0.04
    for a, u0, u1 in ((0.0, bot + 0.03, top), (math.pi, bot + 0.03, 1.40)):    # gold fillets down the centre front and back
        D.strap(cj.trace(D, C, [(a, u) for u in np.linspace(u0, u1, 60)]), False, 0.0034, 2, t=0.0024)
    if cfg["gold"] == "alas":
        cj.filigree(D, C)
    Ls, Ds = [], []
    sides = {"der": (-1,), "dos": (1, -1)}.get(cfg["pauldron"], ())
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s, stud=lambda D, run: [D.stud(i, 0.0036, 0.0024, 2) for i in run])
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
    if kind == "asim":      # hers: a feathered bracer over the right hand, a glove on the left, two plates on the right forearm
        br = cj.layer(skin, C, cj.cut_arm(C, dict(side=-1, s0=BRACER_TOP, zig=(6, 0.034, "pluma"))), BRACER_EASE, NP, sharp=True)
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=1, s0=0.54, zig=(6, 0.022, "pluma"))), cj.EASE_GLOVE, NP, mats=(3, 1), sharp=True)
        pls = [cj.layer(skin, C, cj.cut_arm(C, S), cj.EASE_PLATE + 0.004 * k, NP, mats=(3 if k == 0 else 0, 1), sharp=True)
               for k, S in enumerate((dict(side=-1, s0=0.06, s1=0.86, zig=(6, 0.030, "pluma")), dict(side=-1, s0=0.06, s1=0.52, zig=(6, 0.030, "pluma"))))]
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
    else:                   # a pair: gloves of the second leather to the wrist, a feathered plate over each forearm with its strap
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.54, zig=(6, 0.022, "pluma"))), cj.EASE_GLOVE, NP, mats=(3, 1), sharp=True)
        pl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.02, s1=0.78, zig=(6, 0.032, "pluma"))), cj.EASE_PLATE, NP, mats=(0, 1), sharp=True)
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
    # no knee crease: both boots cover the knee, and the crease's bulge showed navy through the shaft
    cz, yc = M["crotch"], -M["hipf"]
    # the front hip crease: the raised thigh came 1100 mm2 through at 5 mm ease (guard, step); a fold of extra room there
    crease = lambda G: (HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))   # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    tr = cj.layer(skin, C, cl.cut_shorts(C, TROUSERS), EASE_TROUSERS, NP, torso=True, seams=(), trim=0, mats=(5, 5), extra=crease)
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
    if kind in ("lisa", "cola"):        # the thigh pad on his right, over the trousers
        pad = cj.layer(skin, C, cj.cut_legband(C, dict(side=-1, z0=float(up(PAD[0])), z1=float(up(PAD[1])), zig0=(6, 0.026, "pluma"))),
                       EASE_TROUSERS + 0.0045, NP, mats=(0, 1), sharp=True)
        layers.append(pad)
        Dp = cl.Deco(pad)
        p, ax = cl.limb_point(C, "LowerLeg", "UpperLeg", 0.55, -1)
        cl.belt(Dp, p, ax, 0.016, 3, 2, buckle_at=0.30, size=(0.020, 0.022), n=56, reach=0.14)
        decos.append(Dp)
    if kind == "faldones":              # feathered leather flaps on both hips, from under the belt
        F = dict(FLAP, top=cj.BELT_H - cj.BELT_W / 2 + 0.004)
        fl_ = cj.layer(skin, C, cut_flap_feathers(C, F), F["ease"], NP, mats=(3, 1), sharp=True)
        layers.append(fl_)
        Df = cl.Deco(fl_)
        for side in (1, -1):
            for dt in (-0.5, 0.0, 0.5):
                a = side * (F["t"] + dt * F["half"])
                for r2, _ in Df.ring(c + (0, 0, F["top"] - cj.BELT_H - 0.016), (0, 0, 1), a - 0.02, a + 0.02, 3):
                    Df.stud(r2[len(r2) // 2], 0.0036, 0.0022, 2)
        decos.append(Df)
    if kind == "cola":                  # her feather tail, shorter: two layers over his seat, the shortest on top
        top = M["crotch"] + cj.BELT_H - cj.BELT_W * 0.3
        bottom = 0.40 + ctx.dz
        hm = cj.hang_map(C, skin, top, bottom, tr)
        tails = (dict(half=1.15, hem=M["crotch"] - TAIL_HEM[0], lobes=5, depth=0.070, more=0.005, mat=3),
                 dict(half=0.80, hem=M["crotch"] - TAIL_HEM[1], lobes=3, depth=0.060, more=0.010, mat=0))
        for T_ in tails:
            a0, a1 = math.pi - T_["half"], math.pi + T_["half"]
            hemf = lambda t, T_=T_, a0=a0, a1=a1: (T_["hem"] + 0.08 * (1 - np.sin(math.pi * (t - a0) / (a1 - a0))) ** 2   # noqa: E731
                                                   + T_["depth"] * (1 - cj.tooth((t - a0) / (a1 - a0) * T_["lobes"], "pluma")))
            low = cj.BELT_W * 0.2 + 0.003
            decos.append(cj.sheet(C, skin, tr, hm, dict(bottom=bottom, span=lambda v, a0=a0, a1=a1: (a0, a1), top=top - low, drop0=low, hem=hemf,
                                                        nu=T_["lobes"] * 8 + 1, nv=22, ease=(0.0024 + T_["more"], 0.010 + T_["more"]), flare=0.22,
                                                        folds=(10.0, 0.020), mats=(T_["mat"], 1), band=(1, 1), rachis=8, hold=0.018)))
    return cj.piece("cuero_piernas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    from taller import comunes
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))      # noqa: E731
    if kind == "pluma":
        Lb, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(BOOT_TOP)), straps=((u(0.13), 0.016),), cuff=0, mats=BOOT_MATS, ease=EASE_BOOT))
        cuff = cj.layer(skin, C, cj.cut_legband(C, dict(z0=u(CUFF[0]), z1=u(CUFF[1]), zig0=(6, 0.045, "pluma"))), EASE_BOOT + 0.0045, NP, mats=(0, 1), sharp=True)
        layers = Lb + [cuff]
    else:
        S = STRAPPED
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(S["top"]), tab=S["tab"]), straps=tuple((u(z), 0.018) for z in S["straps"]),
                                                  cuff=S["cuff"], mats=BOOT_MATS, ease=EASE_BOOT))
    return cj.piece("cuero_botas_m", SSET, ctx.body, ctx.rig, skin, layers, Db, keys)


# ------------------------------------------------------------------ keys, lightening, naming

def null_key(body):
    kb = body.data.shape_keys.key_blocks
    return next((n for n in ("Jaw_Wide", "Nose_Long", "Eyes_Big", "Ears_Long") if n in kb), None)


def settle(ob, null):
    """Every key without what Even's line smoothing adds to all shapes but the basis (luchador_grulla.settle_keys, Bitacora
    2026-11-30: a body with six bars moved wore it six times): null is a key that does not touch the piece; it goes, and so do keys
    that move nothing."""
    me = ob.data
    if not me.shape_keys or null not in me.shape_keys.key_blocks:
        return
    kb = me.shape_keys.key_blocks
    n = len(me.vertices)

    def get(k):
        a = np.empty(3 * n)
        k.data.foreach_get("co", a)
        return a.reshape(-1, 3)
    X0 = get(kb[0])
    N = get(kb[null]) - X0
    print("  %s: error comun de las claves %.1f mm" % (ob.name, np.linalg.norm(N, axis=1).max() * 1000))
    for k in list(kb)[1:]:
        if k.name != null:
            k.data.foreach_set("co", (get(k) - N).ravel())
    ob.shape_key_remove(kb[null])
    for k in list(me.shape_keys.key_blocks)[1:]:
        if np.abs(get(k) - X0).max() < 1e-4:
            ob.shape_key_remove(k)


def lighten(ctx, ob, budget, cover=True):
    """cuero_juegos.lighten for one piece of his: the error measured over the basis, guard, seated and his two extreme keys."""
    import cuero_juegos as cj
    import malla_ligera as ml
    skin = ctx.skin
    shapes = ml.shapes_of(ob, ctx.rig, (ctx.poses["guardia"], ctx.poses["sentada"]), ("Weight_Heavy", "Muscle_High"))
    if cover:
        h, _ = cj.covered(shapes[0], cj.faces_of(ob)[0], cj.samples(skin.P0, skin.T), cj.sample_normals(skin.P0, skin.T))
    ml.lighten(ob, shapes, budget, cap=cj.LIGHT_CAP)
    if cover:
        cj.recover(ob, skin, ctx.body, np.where(h > 0.0005)[0])


def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    cl.RARITY = "Epico"         # (cl.assemble writes SET[RARITY]; the props are set right below)
    cj.TRIM[0] = cj.PALETTE[SSET]["trim_w"]
    fn = dict(chest=chest, arms=arms, legs=legs, feet=feet)[slot]
    ob = fn(ctx, CHESTS[kind] if slot == "chest" else kind, keys)
    ob.name = ob.data.name = "cuero_%s_m_%s" % (dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")[slot], kind)
    if light:
        budget = TRIS["chest2" if kind == "alto_dos" else slot if slot != "legs" else {"cola": "tail", "faldones": "flaps"}.get(kind, "legs")]
        lighten(ctx, ob, budget, cover=slot != "arms")
    nk = null_key(ctx.body)
    if keys and nk:
        settle(ob, nk)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, SETNAME, "Cuero", "Cuero", len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices, claves %s" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices),
                                                                [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []))
    sys.stdout.flush()
    return ob


# ------------------------------------------------------------------ tiles, kit, export

MAIN_VIEWS = (("frente", "abajo", 0, 0.56, 1.22, 0), ("34", "abajo", 30, 0.56, 1.22, 0), ("perfil", "abajo", 90, 0.56, 1.22, 0),
              ("espalda", "abajo", 180, 0.56, 1.22, 0), ("34atras", "abajo", -145, 0.56, 1.22, 0),
              ("p_paso", "paso", 30, 0.56, 1.22, 0), ("p_guardia", "guardia", 30, 0.56, 1.22, 0), ("p_correr", "correr", -50, 0.56, 1.22, 0),
              ("p_sentada", "sentada", 35, 0.46, 1.05, 0), ("p_arriba", "arriba", 20, 0.58, 1.30, 0),
              ("b70_34", "abajo", 30, 0.56, 1.22, 70), ("b100_34", "abajo", 30, 0.56, 1.22, 100),
              ("b70_guardia", "guardia", 30, 0.56, 1.22, 70), ("b100_guardia", "guardia", 30, 0.56, 1.22, 100), ("b100_sentada", "sentada", 35, 0.46, 1.05, 100))
DETAIL_VIEWS = (("c_pecho", "abajo", 10, 0.78, 0.30), ("c_hombrera", "abajo", 55, 0.78, 0.28), ("c_espalda", "abajo", 180, 0.72, 0.36),
                ("c_cinto", "abajo", 30, 0.55, 0.32), ("c_brazal", "guardia", 40, 0.74, 0.34), ("c_bota", "abajo", 30, 0.22, 0.30))
PAIR_VIEWS = (("f", 0), ("34", 30), ("atras", -150))
QUICK = ("frente", "34", "espalda", "p_guardia", "p_sentada")


def wear(ctx, obs, c):
    keys = ("pecho_" + c["chest"], "guantes_" + c["arms"], "piernas_" + c["legs"], "botas_" + c["feet"])
    on = [o for n, o in obs.items() if n in keys]
    for o in obs.values():
        o.hide_render = o not in on
    ctx.pieces = on
    return on


def tiles(ctx, obs, quick=False):
    import custodia_sanador_m as cm
    from taller import entrega
    os.makedirs(TILES, exist_ok=True)
    wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False        # open_sex hides the body
    wear(ctx, obs, look(0))
    for nm, pose, rz, pv, oz, b in MAIN_VIEWS:
        if quick and nm not in QUICK:
            continue
        entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=b, altura=HEIGHT)
    for nm, pose, rz, pv, oz in () if quick else DETAIL_VIEWS:
        entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, pose=pose, altura=HEIGHT)
    for k in range(0 if quick else len(LOOKS)):
        wear(ctx, obs, look(k))
        for nm, rz in PAIR_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (k, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
    ctx.set_pose("abajo", 0)
    return list(wig or ())


def kit_objects(ctx):
    return {o.name[len("cuero_"):].replace("_m_", "_"): o for o in ctx.pieces if o.name.startswith("cuero_") and "_m_" in o.name}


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
    nk = null_key(ctx.body)
    keys = False if quick else tela.llaves(ctx) + ([nk] if nk else [])
    print("claves", keys, "crotch %.4f dz %.4f" % (ctx.C.M["crotch"], ctx.dz))
    obs = {}
    want = [look(0)] if quick else [look(k) for k in range(len(LOOKS))]
    for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
        for kind in dict.fromkeys(c[slot] for c in want):
            obs["%s_%s" % (name, kind)] = build(ctx, slot, kind, keys, light=not quick)
    ctx.pieces = list(obs.values())
    if not quick:
        bpy.ops.wm.save_as_mainfile(filepath=KIT, copy=True)
        print("GUARDADO", KIT)
        cl.measure(ctx.body, ctx.rig, ctx.skin, wear(ctx, obs, look(0)), "m")
        sys.stdout.flush()
    wig = tiles(ctx, obs, quick) if "sin_hojas" not in args else []
    if not quick:
        base = wear(ctx, obs, look(0))
        for o in [o for o in obs.values() if o not in base]:
            bpy.data.objects.remove(o)
        for o in base:
            o.hide_render = False
        for o in wig:       # the sheet hair
            bpy.data.objects.remove(o)
        bpy.ops.wm.save_as_mainfile(filepath=KIT_BASE, copy=True)
        print("GUARDADO", KIT_BASE)
        if "sin_exportar" not in args:
            export_all()


def export_piece(objname, outname):
    """cuero_ligero.export for one object of the kit, without its unused material slots (Unity makes a material of each)."""
    import bpy
    import armadura_pesada as ap
    import gotica_casco as gc
    bpy.ops.wm.open_mainfile(filepath=KIT)
    ob = bpy.data.objects[objname]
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
        me.vertices.foreach_set("co", [c for k in me.shape_keys.reference_key.data for c in k.co])
        for kb in me.shape_keys.key_blocks:
            kb.value = 0.0
    me.update()
    me.calc_loop_triangles()
    print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (outname, len(me.loop_triangles), len(me.vertices),
                                                                       len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0,
                                                                       [m.name for m in me.materials]))
    fbx = os.path.join(OUT, outname + ".fbx")
    gc.export(rig, [ob], fbx)
    ap.verify(fbx, [outname])
    sys.stdout.flush()


def export_all():
    for k in range(len(LOOKS)):
        c = look(k)
        for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
            export_piece("cuero_%s_m_%s" % (name, c[slot]), "cuero_%s_halcon_s%d_m" % (name, k))
    os.makedirs(MAPS, exist_ok=True)        # the same maps as hers (Unity has them): a copy next to his FBX
    src = os.path.join(OUT, "texturas")
    for f in os.listdir(src):
        if f.startswith("cuero_halcon_"):
            shutil.copyfile(os.path.join(src, f), os.path.join(MAPS, f))


def hojas_pillow():
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    v = [x[0] for x in MAIN_VIEWS]
    H = SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[10:]]], os.path.join(SHEET_DIR, "cuerpos_pesado_musculoso.jpg"), SHEET_PX, H,
                    etiquetas=[["pesado", "musculoso", "pesado", "musculoso", "musculoso"]])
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
