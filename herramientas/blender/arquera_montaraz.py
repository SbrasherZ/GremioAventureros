"""Uncommon archer cloth set "del Montaraz" of the WOMAN: her version of his ranger (arquero_poco_m.py), almost the same
(author 2026-12-10): the quilted wool jack, the mantle with the hood lowered, bracer and glove, soft boots, the same wools,
linen and leathers (his materials and 2K maps: arquero_poco_*), with a little more fan service and a woman's comfort:
a fitted waist (the jack follows her, a leather cincher on some seeds), a laced front or a V that shows a little cleavage
over a scooped shirt, a shorter skirt slit wide in front over wool shorts, thigh-high soft boots. Still a practical ranger:
chest covered, no underwear on show (book 12, 2026-11-28). arquera_poco.py (the elven Uncommon) stays as it is.

    blender -b --factory-startup --threads 2 --python arquera_montaraz.py -- [rapido] [sin_hojas] [sin_exportar] [seed=K ...]
        default        build every variant, save salida/Armaduras/arquera_montaraz_f.blend (+ _base with seed 0 alone, for calidad.py),
                       tiles, export the 8 seeds
        rapido         seed 0 (or the seed=K given) without keys nor lightening, a few tiles (to iterate)
        solo_hojas     the tiles from the saved kit; solo_exportar: only the FBX (and maps)
    python arquera_montaraz.py hojas     (Pillow: the gallery sheets from the tiles)

Seeds keep his wool, linen and leather; they change the cut: neck (high, V over a scooped shirt, laced front), mantle (short,
long down the back, none), pauldron (bow arm, both, none), quiver strap, leather cincher, gloves, skirt (leaf-pointed, short,
none) over shorts or long trousers, boots (thigh-high cuffed, thigh-high strapped, his cuffed under the knee).
FBX: arquera_montaraz_{pecho,brazales,piernas,botas}_s<k>_f into salida/Armaduras/arquera_montaraz/ (not into Unity).
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import arquero_poco_m as am        # noqa: E402  his set: materials, quilting, mantle, skirt halves, numbers
import cuero_halcon_m as hm_       # noqa: E402  settle, null_key, export_piece, views
import malla_oso_m as mo           # noqa: E402  slit numbers, pauldron, baldric, hip crease

OUT = os.path.join(HERE, "salida", "Armaduras")
DEST = os.path.join(OUT, "arquera_montaraz")            # FBX and maps (the coordinator hands them to Unity)
TILES = os.path.join(OUT, "_tiles_arquera_montaraz")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "arquera_montaraz")
KIT = os.path.join(OUT, "arquera_montaraz_f.blend")
KIT_BASE = os.path.join(OUT, "arquera_montaraz_f_base.blend")
HEIGHT = 1.70
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY, SETNAME = am.RARITY, am.SETNAME
PRE = "arquera_montaraz_"
SSET = "arquera_montaraz_f"
LEATHER, TRIM, METAL, LEATHER2, LINEN, JACK, CLOAK, TROUSER = range(8)     # his slots (am.mats)
KEYS_EXTRA = ("Weight_Heavy", "Weight_Thin", "Hips_Wide", "Thighs_Thick", "Glutes_Big")   # with the bust chain; the rest: Unity's FemaleKeyProxies

# ------------------------------------------------------------------ her cut: heights in bust heights over the crotch (cl.Ctx.torso)
SHIRT_LOW, SHIRT_COLLAR, SLEEVES = am.SHIRT_LOW, am.SHIRT_COLLAR, am.SLEEVES
NECKS = dict(alto=dict(v=(1.30, 1.45, 0.040)),                            # his high collar; the shirt's collar shows in it
             v=dict(v=(1.02, 1.32, 0.062), scoop=(1.15, 0.085)),          # V down between the breasts; the shirt scooped (bust heights at the centre, m half
             lazo=dict(v=(1.22, 1.40, 0.055), scoop=(1.21, 0.080), gap=0.011))   # width where it meets the collar): a little cleavage, the bra never
LACE = dict(pitch=0.030, w=0.0034, t=(0.0024, 0.0034), tilt=0.55, half=0.20, n=9)   # laced front: m between crosses, cord width, cord over the
# shirt (the two of a cross apart), rad the axis leans (the cross' slope), rad each cord runs either side of the front, points a cord
CINCH = dict(h=0.60, w=0.024, gap=0.031, buckle=0.43)      # leather cincher on the jack: bust heights of the lower strap, m wide, m to the upper one,
# run share of the buckles (a fitted waist: the jack already follows her)
MANTLE = {k: dict(v, front=1.22) for k, v in am.MANTLE.items()}    # his front 1.10 / 1.02 hid her neckline (and read as a bib on him):
# a capelet over the shoulders and the upper chest, the hood's roll round the neck
PAULDRON = dict(mo.PAULDRON, r=0.068, lens=(0.172, 0.135, 0.100, 0.064), ease=0.027)     # his, sized to her shoulder
PAULDRON_PAIR = dict(mo.PAULDRON_PAIR, r=0.068, lens=(0.160, 0.118, 0.077), ease=0.027)
SHORTS = dict(top=0.160, in_=-0.085, out=-0.085)        # wool shorts: 8.5 cm under the crotch; thigh-high boots leave a band of thigh
TROUSERS = am.TROUSERS                                   # his long trousers (into the knee boots)
SKIRTS = {"hoja": dict(am.SKIRTS["hoja"], hem=0.150, flare=0.060, leaf=(5, 0.035)),    # his 0.250: to mid thigh, leaf tips at the front and back
          "corta": dict(am.SKIRTS["corta"], hem=0.085, flare=0.090)}                    # a frill over the shorts
SLIT = dict(mo.SLIT, front=(0.04, 0.42))     # rad: half opening at the hem in front (his 0.30): the thigh shows at the step
BOOTS = {"muslo": dict(top=0.720, cuff=0.055, straps=(0.13,)),                    # thigh-high, the top turned down (cuero_ligero 0.69-0.74)
         "correas": dict(top=0.735, cuff=0.0, straps=(0.665, 0.45, 0.25, 0.13)),   # thigh-high, strapped over the thigh, the calf and the ankle
         "alta": dict(top=am.BOOT_TOP, cuff=am.CUFF, straps=(0.13,))}              # his: under the knee, with the long trousers

CHESTS = {"lazo_manto_izq_carcaj": dict(neck="lazo", mantle="corto", pauldron="izq", baldric=True, cinch=False),
          "v_capa_carcaj": dict(neck="v", mantle="largo", pauldron=None, baldric=True, cinch=False),
          "alto_dos_carcaj_faja": dict(neck="alto", mantle=None, pauldron="dos", baldric=True, cinch=True),
          "v_manto_izq_faja": dict(neck="v", mantle="corto", pauldron="izq", baldric=False, cinch=True),
          "lazo_capa_izq": dict(neck="lazo", mantle="largo", pauldron="izq", baldric=False, cinch=False),
          "v_izq_carcaj_faja": dict(neck="v", mantle=None, pauldron="izq", baldric=True, cinch=True),
          "alto_capa_carcaj": dict(neck="alto", mantle="largo", pauldron=None, baldric=True, cinch=False),
          "lazo_manto_dos": dict(neck="lazo", mantle="corto", pauldron="dos", baldric=False, cinch=False)}
LEGS = {"hoja": dict(skirt="hoja", cut="short"), "corta": dict(skirt="corta", cut="short"),
        "calzas": dict(skirt="hoja", cut="long"), "short": dict(skirt=None, cut="short")}
LOOKS = tuple((c, ("arquero", "par")[k % 2], ("hoja", "corta", "short", "calzas", "corta", "hoja", "short", "calzas")[k],
               ("muslo", "correas", "muslo", "alta", "muslo", "correas", "correas", "alta")[k]) for k, c in enumerate(CHESTS))
for _c, _a, _l, _f in LOOKS:        # long trousers go into his knee boots, the shorts into thigh-high ones
    assert (LEGS[_l]["cut"] == "long") == (_f == "alta"), (_l, _f)
LABELS_ES = dict(lazo="corpiño con cordones", v="escote en V", alto="cuello alto", corto="manto", largo="esclavina larga",
                 izq="hombrera izq.", dos="2 hombreras", arquero="brazal + guante de tiro", par="2 guantes + brazal",
                 hoja="falda en hojas + short", corta="falda corta + short", short="short", calzas="falda en hojas + calzas",
                 muslo="bota al muslo con vuelta", correas="bota al muslo con correas", alta="bota con vuelta")


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    s = CHESTS[c["chest"]]
    bits = [LABELS_ES[s["neck"]]] + [LABELS_ES[s[x]] for x in ("mantle", "pauldron") if s[x]]
    bits += ["carcaj"] * s["baldric"] + ["faja"] * s["cinch"]
    return "s%d: %s / %s / %s / %s" % (c["k"], ", ".join(bits), LABELS_ES[c["arms"]], LABELS_ES[c["legs"]], LABELS_ES[c["feet"]])


# ------------------------------------------------------------------ builders

def cut_shirt(C, S):
    """cj.cut_shirt with a scoop in front: (bust heights at the centre, m half width where it meets the collar)."""
    import cuero_juegos as cj
    base = cj.cut_shirt(C, S)

    def d(P, w):
        dd = base(P, w)
        if S.get("scoop"):
            a, h, bt = C.torso(P)
            h0, ws = S["scoop"]
            top = h0 + (1.65 - h0) * np.clip(a / ws, 0, 1) ** 2
            dd = np.where(bt < 0.5, np.minimum(dd, (top - h) * C.M["nipH"]), dd)
        return dd
    return d


def cut_vest(C, S):
    """cl.cut_vest with an optional lacing gap (m half width) in front from the hem up into the V."""
    import cuero_ligero as cl
    import banador_f as bf

    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        v0, v1, vw = S["v"]
        fr = np.minimum(vw * (h - v0) / (v1 - v0), vw * 1.15)
        if S.get("gap"):
            fr = np.maximum(fr, S["gap"])
        o = cl.lerp(fr, S["nape"] * bf.smoothstep(v1 - 0.06, v1, h) - 0.01, bt)
        dd = np.minimum(a - o, (h - S["bot"]) * nH)
        dd = np.minimum(dd, (0.4 - w("Neck")) * 0.06)
        return cl.no_limbs(dd, w, S["arm"])
    return d


def shirt_layer(C, skin, NP, neck, bot):
    """cj.shirt_layer with her neckline: all its hems in linen (a leather binding on a scoop read as a strap). Under a laced
    front it goes down to the jack's hem (from SHIRT_LOW the gap showed the belly)."""
    import cuero_juegos as cj
    import banador_f as bf
    low = bot - 0.05 if neck.get("gap") else SHIRT_LOW
    S = dict(bot=low, front=low, collar=SHIRT_COLLAR, scoop=neck.get("scoop"))
    L = cj.layer(skin, C, cut_shirt(C, S), cj.EASE_SHIRT, NP, torso=True, split=False, trim=0.0035, mats=(LINEN, TRIM))
    cj.keep_mat(L, lambda c, d: np.zeros(len(c), bool), LINEN)
    L.wall_mat = LINEN
    G0 = bf.mix(L.cl.S, skin.P0, L.cl.n)
    zc = C.B["Neck"][2] + SHIRT_COLLAR
    L.off = L.off + 0.0016 * bf.smoothstep(zc - 0.03, zc, G0[:, 2]) + 0.0012 * bf.smoothstep(C.z(1.14), C.z(1.22), G0[:, 2])
    L.base = None
    L.shape(skin.P0, NP)
    return L


def lacing(C, shirt, bot, top):
    """Crossed cords over the shirt in the jack's front gap, from over the hem up to under the V; their ends go under the
    jack's bound edges (7 mm over the shirt), as into eyelets."""
    import cuero_ligero as cl
    S = LACE
    D = cl.Deco(shirt)
    yc = -C.M["hipf"]
    z0, z1 = C.z(bot) + 0.018, C.z(top) - 0.012
    for z in np.arange(z0, z1, S["pitch"]):
        for s, t in ((1, S["t"][0]), (-1, S["t"][1])):
            ax = (s * math.sin(S["tilt"]), 0.0, math.cos(S["tilt"]))
            for run, closed in D.ring((0.0, yc, float(z)), ax, -S["half"], S["half"], S["n"]):
                D.strap(run, closed, S["w"], LEATHER2, t=t)
    return D


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    neck = NECKS[cfg["neck"]]
    bot = (cj.BELT_H + cj.BELT_W / 2 + am.OVER_BELT) / nH
    shirt = shirt_layer(C, skin, NP, neck, bot)
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=SLEEVES, arm=cj.SLEEVE_ARM)), cj.EASE_SLEEVE, NP, trim=0, mats=(LINEN, LINEN),
                       extra=cj.sleeve_creases(C, SLEEVES))
    n, dep, hq = am.QUILT
    quilt = lambda G: dep * np.clip(3.0 * np.minimum(np.abs(np.sin(am.torso_ang(C, G) * n / 2 + G[:, 2] * math.pi / hq)),      # noqa: E731
                                                     np.abs(np.sin(am.torso_ang(C, G) * n / 2 - G[:, 2] * math.pi / hq))), 0, 1)
    jack = cj.layer(skin, C, cut_vest(C, dict(v=neck["v"], gap=neck.get("gap"), nape=am.NAPE, bot=bot, arm=am.JACK_ARM)), am.JACK_EASE, NP,
                    torso=True, split=False, trim=0, mats=(JACK, JACK), extra=quilt)
    layers, decos = [shirt, sleeves, jack], [cj.edging(jack, am.JACK_EDGE, LEATHER)]
    if neck.get("gap"):
        decos.append(lacing(C, shirt, bot, neck["v"][0]))
    yc = -C.M["hipf"]
    if cfg["cinch"]:        # two leather straps round the waist over the jack, buckled to her left of the front
        D = cl.Deco(jack)
        for z in (C.z(CINCH["h"]), C.z(CINCH["h"]) + CINCH["gap"]):
            runs = [r for r in D.ring((0.0, yc, z), (0, 0, 1), n=120) if len(r[0]) > 3]
            for run, closed in runs:
                D.strap(run, closed, CINCH["w"], LEATHER2, t=cj.BELT_T + 0.002)
            run = max(runs, key=lambda r: len(r[0]))[0]
            D.buckle(run[int(CINCH["buckle"] * (len(run) - 1))], 0.026, CINCH["w"] + 0.004, METAL, z=cj.BELT_T + 0.002 - 0.0006)
        decos.append(D)
    if cfg["baldric"]:      # the quiver's strap from the right shoulder down to the left hip, between the breasts
        B = am.BALDRIC
        D = cl.Deco(jack)
        ax = (math.sin(B["tilt"]), 0.0, math.cos(B["tilt"]))
        runs = [r for r in D.ring((0.0, yc, C.z(B["c"])), ax, n=120) if len(r[0]) > 3]
        for run, closed in runs:
            D.strap(run, closed, B["w"], LEATHER2, t=cj.BELT_T + 0.002 + 0.003 * cfg["cinch"])     # over the cincher where they cross
        run = max(runs, key=lambda r: len(r[0]))[0]
        D.buckle(run[int(B["buckle"] * (len(run) - 1))], 0.034, B["w"] + 0.004, METAL, z=cj.BELT_T + 0.002 - 0.0006)
        decos.append(D)
    if cfg["mantle"]:       # his mantle, hood lowered in a roll round the neck and bunched on the nape
        W = dict(MANTLE[cfg["mantle"]], top=(C.B["Neck"][2] + 0.040 - C.M["crotch"]) / nH)
        H = am.HOOD

        def roll(G, W=W, H=H):
            a, h, bt = C.torso(G)
            z = C.z(W["top"])
            rw = H["roll_w"] * (1 + H["back_w"] * bt)
            fade = 1 - bf.smoothstep(z - 2 * H["top_fade"], z - H["top_fade"], G[:, 2])
            return (H["roll"] * (1 + H["back"] * bt) * np.exp(-((G[:, 2] - (z - rw * 0.6)) / rw) ** 2)
                    + fade * H["fold"] * np.sin((G[:, 2] - z) / H["pitch"] * 2 * math.pi + 2.2 * np.sin(am.torso_ang(C, G) * 2)))
        Lc = cj.layer(skin, C, am.cut_mantle(C, W), am.MANTLE_EASE, NP, trim=0, extra=roll, mats=(CLOAK, CLOAK), sharp=bool(W["teeth"]))
        layers.append(Lc)
        decos.append(cj.edging(Lc, am.MANTLE_EDGE, TRIM))
    sides = {"izq": (1,), "dos": (1, -1)}.get(cfg["pauldron"], ())     # the bow arm is her left (+x)
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s,
                 stud=lambda D, run: [D.stud(i, 0.0038, 0.0024, METAL) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        layers += a
        decos += b
    return cj.piece(PRE + "pecho_f", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def arms(ctx, kind, keys):
    return am.arms(ctx, kind, keys)     # his bracer and gloves as they are (build renames the piece)


def legs(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin, M = ctx.C, ctx.skin, ctx.C.M
    NP = bf.vnormals(skin.P0, skin.T)
    cz, yc = M["crotch"], -M["hipf"]
    L_ = LEGS[kind]
    crease = lambda G: (mo.HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))   # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - mo.WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    nf, df = am.TROUSER_FOLDS
    folds = lambda G: crease(G) + df * np.abs(np.sin(cj.leg_ang(C, G) * nf / 2)) * (1 - bf.smoothstep(cz - 0.02, cz + 0.02, G[:, 2]))   # noqa: E731
    cut = SHORTS if L_["cut"] == "short" else TROUSERS
    tr = cj.layer(skin, C, cl.cut_shorts(C, cut), am.EASE_TROUSERS, NP, torso=True, seams=(), trim=0.004 if L_["cut"] == "short" else 0,
                  mats=(TROUSER, TROUSER), extra=folds)
    layers, decos = [tr], []
    D = cl.Deco(tr)
    runs = D.ring(np.array([0.0, yc, cz + cj.BELT_H]), (0, 0, 1), n=96)
    for run, closed in runs:
        D.strap(run, closed, cj.BELT_W, LEATHER, t=cj.BELT_T)
    run = max(runs, key=lambda r: len(r[0]))[0]
    n_ = len(run) - 1
    D.buckle(run[n_ // 2], 0.036, cj.BELT_W + 0.004, METAL, z=cj.BELT_T - 0.0006)
    cj.pouch(D, run[int(0.71 * n_)], 0.056, 0.066, 0.028, LEATHER2, LEATHER, METAL)
    cj.pouch(D, run[int(0.31 * n_)], 0.046, 0.056, 0.024, LEATHER2, LEATHER, METAL)
    decos.append(D)
    if L_["skirt"]:
        S = SKIRTS[L_["skirt"]]
        top = cz + cj.BELT_H + cj.BELT_W * 0.5
        bottom = cz - SKIRTS["hoja"]["hem"] - 0.05 - SKIRTS["hoja"]["leaf"][1]     # (sheet's `bottom` must be the map's)
        hmap = cj.hang_map(C, skin, top, bottom, tr)
        hz = cz - S["hem"]
        nl, dl = S["leaf"] or (1, 0.0)
        hem = lambda t, hz=hz, nl=nl, dl=dl: hz - dl * float(cj.tooth(t * nl / math.pi + 0.5, "pico"))      # noqa: E731
        keep, mo.SLIT = mo.SLIT, SLIT
        try:
            for side in (1, -1):
                decos.append(am.skirt_half(C, skin, tr, hmap, top, hem, S, side, bottom))
        finally:
            mo.SLIT = keep
    ob = cj.piece(PRE + "piernas_f", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)
    n = len(ob.data.vertices)       # the parts for the Sentada key: cj.piece puts the decorations' vertices last, in order
    part = np.zeros(n, np.float32)
    off = n - sum(len(D.v) for D in decos if D.v)
    for k, D in enumerate([D for D in decos if D.v]):
        part[off:off + len(D.v)] = 0 if k == 0 else 2      # 0 belt, 2 the skirt halves
        off += len(D.v)
    ob.data.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part)
    ob["_falda"] = bool(L_["skirt"])
    return ob


def sit_key(ctx, ob):
    """mo.sit_key with her seated pose: the skirt halves laid over the lap (taller.sentada.sit_march)."""
    from taller import contexto, sentada
    assert "parte" in ob.data.attributes, "lighten dropped the parts: sit_key needs them"
    sentada.sit_march(ob, ctx.body, ctx.rig, ctx.skin, 2, (), (), pose=contexto.poses("f")["sentada"])
    ob.data.attributes.remove(ob.data.attributes["parte"])


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    C, skin = ctx.C, ctx.skin
    S = BOOTS[kind]
    layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=S["top"]), straps=tuple((z, 0.016 if z < 0.2 else 0.018) for z in S["straps"]),
                                              cuff=S["cuff"], mats=am.BOOT_MATS, ease=am.EASE_BOOT))
    return cj.piece(PRE + "botas_f", SSET, ctx.body, ctx.rig, skin, layers, Db, keys)


# ------------------------------------------------------------------ assembling

SLOT_NAMES = am.SLOT_NAMES


def lighten(ctx, ob, budget, slot):
    """cuero_juegos.lighten for one piece: the error over the basis, guard, seated, the big bust, the heavy body (and hips on the legs)."""
    import cuero_juegos as cj
    import malla_ligera as ml
    skin = ctx.skin
    own = set(ob.data.shape_keys.key_blocks.keys()) if ob.data.shape_keys else set()
    ks = [k for k in cj.BUST + ("Weight_Heavy",) + (cj.HIPS if slot == "legs" else ()) if k in own]
    shapes = ml.shapes_of(ob, ctx.rig, (ctx.poses["guardia"], ctx.poses["sentada"]), ks)
    cover = slot != "arms"
    if cover:
        h, _ = cj.covered(shapes[0], cj.faces_of(ob)[0], cj.samples(skin.P0, skin.T), cj.sample_normals(skin.P0, skin.T))
    ml.lighten(ob, shapes, budget, cap=cj.LIGHT_CAP)
    if cover:
        cj.recover(ob, skin, ctx.body, np.where(h > 0.0005)[0])


def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    cl.RARITY = "Epico"         # (cl.assemble writes SET[RARITY]; the props are set right below)
    cj.TRIM[0] = 0.006
    cj.mats = am.mats           # his materials, his maps
    fn = dict(chest=chest, arms=arms, legs=legs, feet=feet)[slot]
    ob = fn(ctx, CHESTS[kind] if slot == "chest" else kind, keys)
    ob.name = ob.data.name = "%s%s_f_%s" % (PRE, SLOT_NAMES[slot], kind)
    if light:
        lighten(ctx, ob, am.TRIS[slot], slot)
    nk = hm_.null_key(ctx.body)
    if keys and nk:
        hm_.settle(ob, nk)
    if slot == "legs":
        if ob["_falda"] and keys:
            sit_key(ctx, ob)
        elif "parte" in ob.data.attributes:
            ob.data.attributes.remove(ob.data.attributes["parte"])
        del ob["_falda"]
    ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, SETNAME, "Tela", "Ligera", len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices, claves %s" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices),
                                                                [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []))
    sys.stdout.flush()
    return ob


MAIN_VIEWS = hm_.MAIN_VIEWS + (("b100_frente", "abajo", 0, 0.56, 1.22, 100), ("b100_perfil", "abajo", 90, 0.56, 1.22, 100),
                               ("b100_espalda", "abajo", 180, 0.56, 1.22, 100))
DETAIL_VIEWS = (("c_pecho", "abajo", 10, 0.78, 0.30), ("c_pecho_b100", "abajo", 25, 0.76, 0.32, 100), ("c_espalda", "abajo", 180, 0.72, 0.36),
                ("c_cinto", "abajo", 30, 0.55, 0.32), ("c_brazal", "guardia", 40, 0.74, 0.34), ("c_bota", "abajo", 30, 0.38, 0.40))
PAIR_VIEWS = hm_.PAIR_VIEWS
QUICK = ("frente", "34", "espalda", "p_guardia", "p_sentada", "b100_34", "b100_perfil")


def wear(ctx, obs, c):
    keys = ("pecho_" + c["chest"], "brazales_" + c["arms"], "piernas_" + c["legs"], "botas_" + c["feet"])
    on = [o for n, o in obs.items() if n in keys]
    for o in obs.values():
        o.hide_render = o not in on
    ctx.pieces = on
    return on


def tiles(ctx, obs, quick=False, seeds=None):
    import cuero_juegos as cj
    from taller import entrega
    os.makedirs(TILES, exist_ok=True)
    wig = cj.Wig(ctx.body, ctx.rig, "media_melena")
    ctx.body.hide_render = False        # open_sex hides the body
    wear(ctx, obs, look(seeds[0] if seeds else 0))
    for nm, pose, rz, pv, oz, b in MAIN_VIEWS:
        if quick and nm not in QUICK:
            continue
        entrega.toma(ctx, os.path.join(TILES, ("r_" if quick else "") + nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=b, altura=HEIGHT)
    for v in () if quick else DETAIL_VIEWS:
        nm, pose, rz, pv, oz = v[:5]
        entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, pose=pose, b=v[5] if len(v) > 5 else 0, altura=HEIGHT)
    for k in (seeds or []) if quick else range(len(LOOKS)):
        wear(ctx, obs, look(k))
        for nm, rz in PAIR_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, "%ss%d_%s.png" % ("r_" if quick else "", k, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
        if not quick:       # every seed with the biggest bust too (it deforms most)
            entrega.toma(ctx, os.path.join(TILES, "s%d_b100.png" % k), 30, 0.56, 1.22, PAIR_PX, b=100, altura=HEIGHT)
    ctx.set_pose("abajo", 0)
    return list(wig.new)


def kit_objects(ctx):
    return {o.name[len(PRE):].replace("_f_", "_"): o for o in ctx.pieces if o.name.startswith(PRE) and "_f_" in o.name}


def body_keys(ctx):
    import cuero_juegos as cj
    names = ctx.body.data.shape_keys.key_blocks.keys()
    return [n for n in names if n.startswith("Bust_") and not n.startswith(cj.NO_KEYS)] + [n for n in KEYS_EXTRA if n in names]


def main(args):
    import bpy
    import cuero_ligero as cl
    from taller import contexto, entrega
    if "solo_exportar" in args:
        return export_all()
    if "solo_hojas" in args:
        ctx = contexto.Ctx("f", kit=KIT)
        entrega.luz()
        return tiles(ctx, kit_objects(ctx))
    ctx = contexto.Ctx("f")
    entrega.luz()
    quick = "rapido" in args
    nk = hm_.null_key(ctx.body)
    keys = False if quick else body_keys(ctx) + ([nk] if nk else [])
    print("claves", keys, "crotch %.4f nipH %.4f" % (ctx.C.M["crotch"], ctx.C.M["nipH"]))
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
    cl.measure(ctx.body, ctx.rig, ctx.skin, wear(ctx, obs, look(0)), "f", ctx.C)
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


def export_all():
    os.makedirs(DEST, exist_ok=True)
    hm_.KIT, hm_.OUT = KIT, DEST
    for k in range(len(LOOKS)):
        c = look(k)
        for slot in ("chest", "arms", "legs", "feet"):
            name = SLOT_NAMES[slot]
            hm_.export_piece("%s%s_f_%s" % (PRE, name, c[slot]), "%s%s_s%d_f" % (PRE, name, k))
    maps = os.path.join(DEST, "texturas")       # his maps (the materials are his): a copy next to her FBX
    os.makedirs(maps, exist_ok=True)
    src = os.path.join(OUT, "texturas")
    for f in os.listdir(src):
        if f.startswith(am.PRE):
            shutil.copyfile(os.path.join(src, f), os.path.join(maps, f))
    with open(os.path.join(DEST, "semillas.txt"), "w", encoding="utf-8") as fh:
        fh.write("\n".join(label_es(look(k)) for k in range(len(LOOKS))) + "\n")


def hojas_pillow():
    from taller import entrega
    os.makedirs(SHEET_DIR, exist_ok=True)
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    v = [x[0] for x in MAIN_VIEWS]
    H = SHEET_PX * 1650 // 1000
    entrega.tablero([[t(x) for x in v[:5]]], os.path.join(SHEET_DIR, "hoja.jpg"), SHEET_PX, H)
    entrega.tablero([[t(x) for x in v[5:10]]], os.path.join(SHEET_DIR, "poses.jpg"), SHEET_PX, H)
    b = v[10:]
    entrega.tablero([[t(x) for x in b[:4]], [t(x) for x in b[4:]]], os.path.join(SHEET_DIR, "busto100.jpg"), SHEET_PX, H,
                    etiquetas=[["busto %s" % x[1:].split("_")[0] for x in b[:4]], ["busto %s" % x[1:].split("_")[0] for x in b[4:]]])
    d = [x[0] for x in DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), DETAIL_PX // 2, DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t("s%d_%s" % (k, w)) for k in ks[r:r + 2] for w in [p for p, _ in PAIR_VIEWS] + ["b100"]] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None, None, "busto 100")] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


def hojas_rapidas():
    from taller import entrega
    fs = sorted(f[:-4] for f in os.listdir(TILES) if f.startswith("r_"))
    entrega.tablero([[os.path.join(TILES, f + ".png") for f in fs[r:r + 6]] for r in range(0, len(fs), 6)],
                    os.path.join(TILES, "rapido.jpg"), 400, 660, etiquetas=[fs[r:r + 6] for r in range(0, len(fs), 6)])


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    elif "rapidas" in a:
        hojas_rapidas()
    else:
        main(a)
