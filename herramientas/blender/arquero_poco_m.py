"""Uncommon archer cloth set "del Montaraz" of the MAN (Marksman in cloth): the ranger. His Common (arquero_comun_m.py) is the
linen tunic with the leaf capelet; hers at Uncommon (arquera_poco.py) is the elven fan-service set. His Uncommon is stronger and
more prepared than his Common and firmer than hers: a quilted wool jack (vertical channels, leather binding) over a linen shirt,
a wool mantle with the hood lowered in a roll round the neck (short over the shoulders or long down the back, leaf-pointed hem:
her design language), a leather pauldron on the bow arm, the quiver strap across the chest, a long laced bracer on the bow
arm and a shooting glove on the draw hand, belted wool trousers with the jack's skirt slit for riding (leaf-pointed or
straight), soft boots with a turned cuff or strapped to mid calf. Built on the men's workshop helpers of malla_oso_m.py /
cuero_halcon_m.py (cuero_juegos machinery on contexto.Ctx("m")).

Web references (2026-12-09) in docs/galeria/personajes/arquero_hombre_poco/NOTAS.md.

    blender -b --factory-startup --threads 2 --python arquero_poco_m.py -- [rapido] [sin_hojas] [sin_exportar] [seed=K ...]
        default        build every variant, save salida/Armaduras/arquero_poco_m.blend (+ _base with seed 0 alone, for calidad.py),
                       tiles, export the 8 seeds
        rapido         seed 0 (or the seed=K given) without keys nor lightening, a few tiles (to iterate)
        solo_hojas     the tiles from the saved kit; solo_exportar: only the FBX (and maps)
    python arquero_poco_m.py hojas     (Pillow: the gallery sheets from the tiles)

Seeds keep the wool, the linen and the leather; they change the cut: collar (high or V), mantle (short, long down the back, or
none), pauldron (bow arm, both or none), quiver strap or not, gloves (bracer + shooting glove, or two gloves under the bracer),
skirt (leaf-pointed, short straight or none), boots (cuffed under the knee or strapped mid calf).
FBX: arquero_poco_{pecho,brazales,piernas,botas}_s<k>_m into salida/Armaduras (not into Unity).
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import cuero_halcon_m as hm_       # noqa: E402  the men's helpers: settle, lighten, null_key, export_piece
import malla_oso_m as mo           # noqa: E402  slit skirt numbers, Sentada key, pauldron, crease

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_arquero_poco_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "arquero_hombre_poco")
KIT = os.path.join(OUT, "arquero_poco_m.blend")
KIT_BASE = os.path.join(OUT, "arquero_poco_m_base.blend")
MAPS = os.path.join(OUT, "arquero_poco_m", "texturas")
HEIGHT = 1.80
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY, SETNAME = "PocoComun", "del Montaraz"
PRE = "arquero_poco_"
SSET = "arquero_poco_m"

# material slots (cuero_juegos order for 0-4, then his wools)
LEATHER, TRIM, METAL, LEATHER2, LINEN, JACK, CLOAK, TROUSER = range(8)
TONE = ((0.215, 0.140, 0.092), (0.120, 0.088, 0.066))      # malla_oso_m's leathers: brown, and dark for gloves, boots and straps
LINEN_COL = (0.25, 0.200, 0.145)    # brown wool-linen sleeves (oatmeal reads as bare skin; 0.27 grey read as a plain T-shirt, reviewer 2026-12-09)
JACK_COL = (0.075, 0.135, 0.060)    # forest green wool (hers: arquera_poco PALS[0] leaf)
CLOAK_COL = (0.150, 0.140, 0.105)   # grey-olive wool of the mantle: apart from the green jack and the brown leather (0.23 brown read as a leather bib)
TROUSER_COL = (0.190, 0.160, 0.110)    # (0.085 and 0.150 grey read as tights on the sheet)
BRONZE = (0.55, 0.42, 0.24)
WOOL = dict(src="poly_wool_herringbone", rep=3.0, nor=2.0, mix=0.8, grain=4.0, rough=(0.7, 1.0))   # malla_oso_m's (Unity rows: same rep, nor)

# ------------------------------------------------------------------ his cut: heights in bust heights over the crotch (cl.Ctx.torso)
SHIRT_LOW = 0.95            # the linen under the jack starts here (only collar and sleeves show)
SHIRT_COLLAR = 0.030        # m over the neck's base
SLEEVES = (0.80, 0.80)      # forearm share where the linen sleeves end, under bracer and gloves
NECKS = dict(alto=(1.30, 1.45, 0.040), v=(1.10, 1.38, 0.055))   # V: starts, reaches the half width at, half width (m)
NAPE = 0.066
JACK_ARM = 0.30             # arm weight where the jack's armhole runs (sleeveless over the linen sleeves)
JACK_EASE = 0.0070          # m over the shirt
QUILT_MAP = (4, 0.16, 0.45, 0.45)   # baked quilting: diamonds per tile side (rep 3: 8 cm), groove half width (cell units), normal slope, groove darkening
QUILT = (12, 0.0040, 0.090)  # diamond quilting: diamonds round the torso, depth m, height m; puffed cells with narrow stitch grooves
                             # (20 cells 6 mm and vertical channels 3.8-5.2 mm did not read: smaller than the skin's vertex spacing)
JACK_EDGE = 0.008           # leather binding
OVER_BELT = 0.003
MANTLE = {"corto": dict(front=1.10, back=1.02, rise=0.30, aw=0.19, x=0.40, teeth=None),
          "largo": dict(front=1.02, back=0.15, rise=0.12, aw=0.24, x=0.40, teeth=(16, 0.040))}    # long: a short cloak down the back
MANTLE_EASE = 0.024         # over the jack, its quilting and the quiver strap (at 18 mm the strap came through on the back)
HOOD = dict(roll=0.016, back=1.4, roll_w=0.030, back_w=0.9, fold=0.0016, pitch=0.022, top_fade=0.012)   # the lowered hood: a roll
# round the neck, (1 + back) times fuller and (1 + back_w) times wider behind, where the hood lies bunched on the nape
MANTLE_EDGE = 0.007
PAULDRON = dict(mo.PAULDRON, ease=0.027)     # a cap over the shoulder with belled lames (reviewer 2026-12-09: no bracelets); over the mantle
PAULDRON_PAIR = dict(mo.PAULDRON_PAIR, ease=0.027)
BALDRIC = mo.BALDRIC            # right shoulder down to the left hip: the quiver's strap
TROUSERS = mo.TROUSERS
EASE_TROUSERS = 0.0060
TROUSER_FOLDS = (8, 0.0030)     # soft folds round the leg (folds, depth m); 10 quilted channels 5 mm deep came out through the tall boots
SKIRT_TOP_DROP = mo.SKIRT_TOP_DROP
SKIRTS = {"hoja": dict(hem=0.250, ease=(0.0115, 0.024), flare=0.050, folds=(9.0, 0.012), mats=(JACK, LEATHER), band=(2, 0), leaf=(5, 0.040)),
          "corta": dict(hem=0.150, ease=(0.0115, 0.024), flare=0.080, folds=(9.0, 0.010), mats=(JACK, LEATHER), band=(2, 0), leaf=None)}
EASE_GLOVE = 0.0076
BRACER = dict(s0=0.15, s1=0.98, zig=None, ease=0.0040, laces=(0.30, 0.62))    # on the bow (left) forearm (s: elbow 0, hand 1), over sleeve or glove; to 0.90 left the bare wrist out (gate 1,500-3,200 mm2);
#   s0 0.08 met the pauldron's lames at a bent elbow, and its pointed top read as a crown (reviewer 2026-12-09): straight top
BOOT_TOP = 0.52             # her heights, carried by leg_z
CUFF = 0.06
STRAPPED = mo.STRAPPED
BOOT_MATS = (LEATHER2, LEATHER)
EASE_BOOT = 0.0120  # 3 mm over max trouser folds (0.0060 + 0.0030) so decimated boots never clip trousers
TRIS = dict(chest=30000, arms=9000, legs=24000, feet=9000)

CHESTS = {"alto_manto_izq_carcaj": dict(neck="alto", mantle="corto", pauldron="izq", baldric=True),
          "v_capa_carcaj": dict(neck="v", mantle="largo", pauldron=None, baldric=True),
          "alto_dos_carcaj": dict(neck="alto", mantle=None, pauldron="dos", baldric=True),
          "v_manto_izq": dict(neck="v", mantle="corto", pauldron="izq", baldric=False),
          "alto_capa_izq": dict(neck="alto", mantle="largo", pauldron="izq", baldric=False),
          "v_izq_carcaj": dict(neck="v", mantle=None, pauldron="izq", baldric=True),
          "alto_capa_carcaj": dict(neck="alto", mantle="largo", pauldron=None, baldric=True),
          "v_manto_dos": dict(neck="v", mantle="corto", pauldron="dos", baldric=False)}
ARMS = ("arquero", "par")
LEGS = ("hoja", "corta", "sola")
FEET = ("alta", "corta")
LOOKS = tuple((c, ARMS[k % 2], ("hoja", "corta", "sola", "hoja", "corta", "sola", "hoja", "corta")[k], ("alta", "corta", "alta", "corta", "alta", "alta", "corta", "alta")[k])
              for k, c in enumerate(CHESTS))      # every seed its own chest (pairs read alike, Bitacora 2026-12-09)
LABELS_ES = dict(alto_manto_izq_carcaj="cuello alto, manto, hombrera izq., correa de carcaj", v_capa_carcaj="en V, esclavina larga, carcaj",
                 alto_dos_carcaj="cuello alto, 2 hombreras, carcaj", v_manto_izq="en V, manto, hombrera izq.",
                 alto_capa_izq="cuello alto, esclavina larga, hombrera izq.", v_izq_carcaj="en V, hombrera izq., carcaj",
                 alto_capa_carcaj="cuello alto, esclavina larga, carcaj", v_manto_dos="en V, manto, 2 hombreras",
                 arquero="brazal + guante de tiro", par="2 guantes + brazal", hoja="falda en hojas", corta="falda corta", sola="sin falda",
                 alta="bota con vuelta", corta_b="bota de correas")


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    return "s%d: %s / %s / %s / %s" % (c["k"], LABELS_ES[c["chest"]], LABELS_ES[c["arms"]], LABELS_ES[c["legs"]],
                                       LABELS_ES["alta" if c["feet"] == "alta" else "corta_b"])


# ------------------------------------------------------------------ materials (cj.piece takes them from cj.mats)

def mats(_name=None):
    import armadura_peto_placas as pp
    import armadura_tela as at
    import adornos
    import cuero_juegos as cj
    import cuero_ligero as cl
    L = dict(adornos.LEATHER, **dict(cl.GRAIN, grain=5.5, nor=1.9, rough=(0.58, 0.95)))
    wool = dict(at.DECOR_BORDE, emit=0.0, **WOOL)
    return [pp.pbr_mat(PRE + "cuero", dict(L, col=TONE[0])),
            pp.pbr_mat(PRE + "ribete", dict(L, col=tuple(c * 0.5 for c in TONE[0]), nor=1.4, mix=0.5)),
            pp.pbr_mat(PRE + "metal", dict(pp.SOFT["acero_borde"], col=BRONZE, grain=3.0, mix=0.35, nor=1.0, rough=(0.30, 0.60), emit=0.0)),
            pp.pbr_mat(PRE + "cuero2", dict(L, col=TONE[1])),
            pp.pbr_mat(PRE + "lino", dict(at.DECOR_BORDE, col=LINEN_COL, emit=0.0, **cj.LINEN), sheen=0.3),
            pp.pbr_mat(PRE + "jubon", dict(wool, col=JACK_COL, maps=quilted(pp, PRE + "jubon", dict(wool, col=JACK_COL))), sheen=0.3),
            pp.pbr_mat(PRE + "capa", dict(wool, col=CLOAK_COL), sheen=0.3),
            pp.pbr_mat(PRE + "calzas", dict(wool, col=TROUSER_COL), sheen=0.3)]


def quilted(pp, name, spec):
    """pp.unity_maps plus diamond quilting baked into the maps: puffed cells, narrow stitched grooves darker in the base map.
    Geometry could not carry it (the cloth's smoothing flattens cells smaller than the skin's 1-2 cm triangles)."""
    import bpy
    if bpy.data.materials.get(name):
        return None     # pbr_mat keeps the material made on the first call (mats() runs per piece): its images stay
    maps = pp.unity_maps(name, spec)
    n_, gw, slope, dark = QUILT_MAP
    base, size = pp._pixels(maps["base"], True)
    nor, _ = pp._pixels(maps["nor"], False)
    h_, w_ = base.shape[:2]
    v, u = np.mgrid[0:h_, 0:w_].astype(np.float32)
    a, b = (u / w_ + v / h_) * n_, (u / w_ - v / h_) * n_
    gd = np.minimum(np.abs(a - np.round(a)), np.abs(b - np.round(b)))      # 0 on a stitch line, 0.5 mid-cell
    hgt = np.sqrt(np.clip(gd / gw, 0, 1))
    gy, gx = np.gradient(hgt)
    k = slope / max(float(np.abs(gx).max()), float(np.abs(gy).max()), 1e-6)
    xy = nor[..., :2] * 2 - 1 + np.dstack([-gx * k, -gy * k])
    xy = np.clip(xy, -0.9, 0.9)
    z = np.sqrt(np.clip(1 - (xy ** 2).sum(2), 0.05, 1))
    pp._save(np.dstack([xy * 0.5 + 0.5, z * 0.5 + 0.5, np.ones(z.shape)]), size, maps["nor"], False)
    rgb = base[..., :3] * (1 - dark + dark * hgt)[..., None]
    pp._save(np.dstack([rgb, np.ones(z.shape)]), size, maps["base"], True)
    for im in [im for im in bpy.data.images if os.path.normcase(bpy.path.abspath(im.filepath)) in
               {os.path.normcase(maps["base"]), os.path.normcase(maps["nor"])}]:
        bpy.data.images.remove(im)      # _pixels' check_existing would hand pbr_mat the unquilted pixels still in memory
    return maps


# ------------------------------------------------------------------ builders

def torso_ang(C, G):
    """Angle round the torso's axis, 0 at the front, + his left."""
    return np.arctan2(G[:, 0], -C.M["hipf"] - G[:, 1])


def cut_mantle(C, S):
    """malla_oso_m.cut_mantle with an optional leaf-pointed hem (teeth = points round the body, depth m)."""
    import cuero_juegos as cj
    import cuero_ligero as cl

    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        lo = cl.lerp(S["front"], S["back"], bt) + S["rise"] * np.clip(a / S["aw"], 0, 1) ** 2
        if S.get("teeth"):
            n, dep = S["teeth"]
            lo = lo + dep / nH * (1 - cj.tooth(torso_ang(C, P) * n / (2 * math.pi) + 0.5, "pico"))
        dd = np.minimum((h - lo) * nH, (S["top"] - h) * nH)
        return cl.no_limbs(np.minimum(dd, S["x"] - a), w, 0.25)
    return d


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    bot = (cj.BELT_H + cj.BELT_W / 2 + OVER_BELT) / nH
    shirt = cj.shirt_layer(C, skin, NP, dict(bot=SHIRT_LOW, front=SHIRT_LOW, collar=SHIRT_COLLAR), 0.0035)
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=SLEEVES, arm=cj.SLEEVE_ARM)), cj.EASE_SLEEVE, NP, trim=0, mats=(LINEN, LINEN),
                       extra=cj.sleeve_creases(C, SLEEVES))
    n, dep, hq = QUILT
    quilt = lambda G: dep * np.clip(3.0 * np.minimum(np.abs(np.sin(torso_ang(C, G) * n / 2 + G[:, 2] * math.pi / hq)),      # noqa: E731
                                                     np.abs(np.sin(torso_ang(C, G) * n / 2 - G[:, 2] * math.pi / hq))), 0, 1)
    jack = cj.layer(skin, C, cl.cut_vest(C, dict(v=NECKS[cfg["neck"]], nape=NAPE, bot=bot, arm=JACK_ARM)), JACK_EASE, NP, torso=True,
                    split=False, trim=0, mats=(JACK, JACK), extra=quilt)
    layers, decos = [shirt, sleeves, jack], [cj.edging(jack, JACK_EDGE, LEATHER)]
    yc = -C.M["hipf"]
    if cfg["baldric"]:      # the quiver's strap from the right shoulder down to the left hip, its buckle on the chest
        B = BALDRIC
        D = cl.Deco(jack)
        ax = (math.sin(B["tilt"]), 0.0, math.cos(B["tilt"]))
        runs = [r for r in D.ring((0.0, yc, C.z(B["c"])), ax, n=120) if len(r[0]) > 3]
        for run, closed in runs:
            D.strap(run, closed, B["w"], LEATHER2, t=cj.BELT_T + 0.002)       # a little over the quilting's ridges
        run = max(runs, key=lambda r: len(r[0]))[0]
        D.buckle(run[int(B["buckle"] * (len(run) - 1))], 0.034, B["w"] + 0.004, METAL, z=cj.BELT_T + 0.002 - 0.0006)
        decos.append(D)
    if cfg["mantle"]:       # the wool mantle, its hood lowered in a roll round the neck and bunched on the nape
        W = dict(MANTLE[cfg["mantle"]], top=(C.B["Neck"][2] + 0.040 - C.M["crotch"]) / nH)
        H = HOOD

        def roll(G, W=W, H=H):
            a, h, bt = C.torso(G)
            z = C.z(W["top"])
            rw = H["roll_w"] * (1 + H["back_w"] * bt)
            fade = 1 - bf.smoothstep(z - 2 * H["top_fade"], z - H["top_fade"], G[:, 2])
            return (H["roll"] * (1 + H["back"] * bt) * np.exp(-((G[:, 2] - (z - rw * 0.6)) / rw) ** 2)
                    + fade * H["fold"] * np.sin((G[:, 2] - z) / H["pitch"] * 2 * math.pi + 2.2 * np.sin(torso_ang(C, G) * 2)))
        Lc = cj.layer(skin, C, cut_mantle(C, W), MANTLE_EASE, NP, trim=0, extra=roll, mats=(CLOAK, CLOAK), sharp=bool(W["teeth"]))
        layers.append(Lc)
        decos.append(cj.edging(Lc, MANTLE_EDGE, TRIM))
    sides = {"izq": (1,), "dos": (1, -1)}.get(cfg["pauldron"], ())     # the bow arm is his left (+x)
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s,
                 stud=lambda D, run: [D.stud(i, 0.0040, 0.0026, METAL) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        layers += a
        decos += b
    return cj.piece(PRE + "pecho_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def arms(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    if kind == "arquero":   # the shooting glove on the draw hand (right) alone; the bow hand bare under the bracer
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=-1, s0=0.62)), EASE_GLOVE, NP, mats=(LEATHER2, TRIM), sharp=True)
        Dg = cl.Deco(gl)
        cj.knuckles(Dg, C, -1)
        layers, decos, under = [gl], [Dg], 0.0
    else:                   # a pair of gloves, the bracer over the left one's cuff
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.58)), EASE_GLOVE, NP, mats=(LEATHER2, TRIM), sharp=True)
        Dg = cl.Deco(gl)
        for s in (1, -1):
            cj.knuckles(Dg, C, s)
        layers, decos, under = [gl], [Dg], 0.0020
    B = BRACER
    br = cj.layer(skin, C, cj.cut_arm(C, dict(side=1, s0=B["s0"], s1=B["s1"], zig=B["zig"])), EASE_GLOVE + B["ease"] + under, NP,
                  mats=(LEATHER, TRIM), sharp=True)
    D = cl.Deco(br)
    for s in B["laces"]:
        c, ax = cl.limb_point(C, "LowerArm", "Hand", s, 1)
        cl.belt(D, c, ax, 0.012, LEATHER2, METAL, buckle_at=0.25, size=(0.016, 0.018), n=40, reach=0.08)
    layers.append(br)
    decos.append(D)
    return cj.piece(PRE + "brazales_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def skirt_half(C, skin, tr, hmap, top, hem, S, side, bottom):
    """malla_oso_m.skirt_half with a hem function of the angle (the leaf points)."""
    import cuero_juegos as cj
    import banador_f as bf
    (f0, f1), (b0, b1) = mo.SLIT["front"], mo.SLIT["back"]
    low_ = cj.BELT_W * SKIRT_TOP_DROP + 0.003
    hz = hem(0.0)
    v0 = max(mo.SLIT["start"], (top - low_ - C.M["crotch"]) / max(top - low_ - hz, 1e-6))

    def span(v):
        s = bf.smoothstep(v0, 1.0, v)
        gf, gb = -f0 + (f0 + f1) * s, -b0 + (b0 + b1) * s
        return (gf, math.pi - gb) if side > 0 else (-math.pi + gb, -gf)
    more = mo.OVER_HALF if side < 0 else 0.0
    return cj.sheet(C, skin, tr, hmap, dict(bottom=bottom, span=span, top=top - low_, drop0=low_, hem=hem,
                                            nu=41, nv=22, ease=(S["ease"][0] + more, S["ease"][1] + more), flare=S["flare"],
                                            folds=S["folds"], mats=S["mats"], band=S["band"], closed=False,
                                            follow=lambda T: cj.lerp(cj.FOLLOW[0], cj.FOLLOW[1], (1 - np.cos(T)) / 2) - mo.FOLLOW_SIDE * np.sin(T) ** 2))


def legs(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin, M = ctx.C, ctx.skin, ctx.C.M
    NP = bf.vnormals(skin.P0, skin.T)
    cz, yc = M["crotch"], -M["hipf"]
    crease = lambda G: (mo.HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))   # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - mo.WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    nf, df = TROUSER_FOLDS
    folds = lambda G: crease(G) + df * np.abs(np.sin(cj.leg_ang(C, G) * nf / 2)) * (1 - bf.smoothstep(cz - 0.02, cz + 0.02, G[:, 2]))   # noqa: E731
    tr = cj.layer(skin, C, cl.cut_shorts(C, TROUSERS), EASE_TROUSERS, NP, torso=True, seams=(), trim=0, mats=(TROUSER, TROUSER), extra=folds)
    layers, decos = [tr], []
    D = cl.Deco(tr)
    c = np.array([0.0, yc, cz + cj.BELT_H])
    runs = D.ring(c, (0, 0, 1), n=96)
    for run, closed in runs:
        D.strap(run, closed, cj.BELT_W, LEATHER, t=cj.BELT_T)
    run = max(runs, key=lambda r: len(r[0]))[0]
    n_ = len(run) - 1
    D.buckle(run[n_ // 2], 0.040, cj.BELT_W + 0.004, METAL, z=cj.BELT_T - 0.0006)
    cj.pouch(D, run[int(0.71 * n_)], 0.062, 0.072, 0.030, LEATHER2, LEATHER, METAL)
    cj.pouch(D, run[int(0.31 * n_)], 0.050, 0.060, 0.026, LEATHER2, LEATHER, METAL)       # a ranger carries two
    decos.append(D)
    if kind in SKIRTS:
        S = SKIRTS[kind]
        top = cz + cj.BELT_H + cj.BELT_W * 0.5
        bottom = cz - SKIRTS["hoja"]["hem"] - 0.05 - SKIRTS["hoja"]["leaf"][1]     # (sheet's `bottom` must be the map's)
        hmap = cj.hang_map(C, skin, top, bottom, tr)
        hz = cz - S["hem"]
        nl, dl = S["leaf"] or (1, 0.0)
        hem = lambda t, hz=hz, nl=nl, dl=dl: hz - dl * float(cj.tooth(t * nl / math.pi + 0.5, "pico"))      # noqa: E731  leaf tips at front and back
        for side in (1, -1):
            decos.append(skirt_half(C, skin, tr, hmap, top, hem, S, side, bottom))
    ob = cj.piece(PRE + "piernas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)
    n = len(ob.data.vertices)       # the parts for the Sentada key: cj.piece puts the decorations' vertices last, in order
    part = np.zeros(n, np.float32)
    off = n - sum(len(D.v) for D in decos if D.v)
    for k, D in enumerate([D for D in decos if D.v]):
        part[off:off + len(D.v)] = 0 if k == 0 else 2      # 0 belt, 2 the skirt halves
        off += len(D.v)
    ob.data.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part)
    ob["_sobreveste"] = False
    ob["_falda"] = kind in SKIRTS
    return ob


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    from taller import comunes
    C, skin = ctx.C, ctx.skin
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))      # noqa: E731
    if kind == "alta":      # soft boots under the knee, the shaft's top turned down
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(BOOT_TOP)), straps=((u(0.13), 0.016),), cuff=CUFF, mats=BOOT_MATS, ease=EASE_BOOT))
    else:
        S = STRAPPED
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(S["top"]), tab=S["tab"]), straps=tuple((u(z), 0.018) for z in S["straps"]),
                                                  cuff=S["cuff"], mats=BOOT_MATS, ease=EASE_BOOT))
    return cj.piece(PRE + "botas_m", SSET, ctx.body, ctx.rig, skin, layers, Db, keys)


# ------------------------------------------------------------------ assembling

SLOT_NAMES = dict(chest="pecho", arms="brazales", legs="piernas", feet="botas")


def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    cl.RARITY = "Epico"         # (cl.assemble writes SET[RARITY]; the props are set right below)
    cj.TRIM[0] = 0.006
    cj.mats = mats              # this set's materials for cj.piece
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
    print("FINAL %s: %d triangulos, %d vertices, claves %s" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices),
                                                                [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []))
    sys.stdout.flush()
    return ob


DETAIL_VIEWS = (("c_pecho", "abajo", 10, 0.78, 0.30), ("c_hombrera", "abajo", 55, 0.78, 0.28), ("c_espalda", "abajo", 180, 0.72, 0.36),
                ("c_cinto", "abajo", 30, 0.55, 0.32), ("c_brazal", "guardia", 40, 0.74, 0.34), ("c_bota", "abajo", 30, 0.22, 0.30))
MAIN_VIEWS = mo.MAIN_VIEWS
PAIR_VIEWS = hm_.PAIR_VIEWS
QUICK = hm_.QUICK


def wear(ctx, obs, c):
    keys = ("pecho_" + c["chest"], "brazales_" + c["arms"], "piernas_" + c["legs"], "botas_" + c["feet"])
    on = [o for n, o in obs.items() if n in keys]
    for o in obs.values():
        o.hide_render = o not in on
    ctx.pieces = on
    return on


def tiles(ctx, obs, quick=False, seeds=None):
    import custodia_sanador_m as cm
    from taller import entrega
    os.makedirs(TILES, exist_ok=True)
    wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False        # open_sex hides the body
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


def kit_objects(ctx):
    return {o.name[len(PRE):].replace("_m_", "_"): o for o in ctx.pieces if o.name.startswith(PRE) and "_m_" in o.name}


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
    print("claves", keys, "crotch %.4f dz %.4f nipH %.4f" % (ctx.C.M["crotch"], ctx.dz, ctx.C.M["nipH"]))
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


def export_all():
    hm_.KIT = KIT
    for k in range(len(LOOKS)):
        c = look(k)
        for slot in ("chest", "arms", "legs", "feet"):
            name = SLOT_NAMES[slot]
            hm_.export_piece("%s%s_m_%s" % (PRE, name, c[slot]), "%s%s_s%d_m" % (PRE, name, k))
    os.makedirs(MAPS, exist_ok=True)        # the maps the FBX's materials read, next to them
    src = os.path.join(OUT, "texturas")
    for f in os.listdir(src):
        if f.startswith(PRE):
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
                    etiquetas=[["pesado y musculoso"] * len(v[10:])])
    d = [x[0] for x in DETAIL_VIEWS]
    entrega.tablero([[t(x) for x in d[:3]], [t(x) for x in d[3:]]], os.path.join(SHEET_DIR, "primeros_planos.jpg"), DETAIL_PX // 2, DETAIL_PX // 2)
    ks = list(range(len(LOOKS)))
    filas = [[t("s%d_%s" % (k, w)) for k in ks[r:r + 2] for w, _ in PAIR_VIEWS] for r in range(0, len(ks), 2)]
    labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None, None)] for r in range(0, len(ks), 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "semillas.jpg"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


def hojas_rapidas():
    """The quick run's tiles in one sheet (to iterate)."""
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
