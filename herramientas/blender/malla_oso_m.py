"""Mail set "del Oso Gris" of the MAN (Warrior / Knight in mail), Common: the woman's Oso (guerrero_oso.py) is a leather
cuirass over short mail with fur; his is the plain hauberk look, less fan service and firmer than hers: a quilted gambeson
(stand collar, quilted sleeves to the wrist), a mail hauberk with elbow or forearm sleeves and a skirt to mid thigh slit
front and back, a sleeveless wool surcoat over it (long to the knee, short, or none), the coif lowered round the neck
(or none), hardened leather spaulders (right, both or none), mail chausses or padded trousers, leather or mail gloves,
boots. Same mail and leather as hers (oso_malla maps: the 2K ring normal map of fl.mail_maps); built on the men's
workshop helpers of cuero_halcon_m.py (cuero_juegos machinery on contexto.Ctx("m")).

Web references (2026-12-09) in docs/galeria/personajes/malla_hombre/NOTAS.md.

    blender -b --factory-startup --threads 2 --python malla_oso_m.py -- [rapido] [sin_hojas] [sin_exportar]
        default        build every variant, save salida/Armaduras/malla_oso_m.blend (+ _base with seed 0 alone, for calidad.py),
                       tiles, export the 8 seeds
        rapido         seed 0 without keys nor lightening, five tiles (to iterate)
        solo_hojas     the tiles from the saved kit; solo_exportar: only the FBX (and maps)
    python malla_oso_m.py hojas     (Pillow: the gallery sheets from the tiles)

Seeds keep the mail, the wool and the leather; they change the cut: surcoat (long, short or none), coif lowered or not,
spaulders (right, both, none), mail sleeves (elbow or forearm), legs (mail chausses or padded trousers), belt (pouch or
plain), gloves (leather gauntlet or mail mitten), boots (tall strapped or mid-calf turned cuff).
FBX: malla_{pecho,guantes,piernas,botas}_oso_s<k>_m into salida/Armaduras (not into Unity).
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

import cuero_halcon_m as hm_       # noqa: E402  the men's helpers: settle, lighten, null_key, tiles' views

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_malla_oso_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "malla_hombre")
KIT = os.path.join(OUT, "malla_oso_m.blend")
KIT_BASE = os.path.join(OUT, "malla_oso_m_base.blend")
MAPS = os.path.join(OUT, "malla_oso_m", "texturas")
HEIGHT = 1.80
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 900, 480
RARITY, SETNAME = "Comun", "del Oso Gris"
SSET = "malla_oso_m"

# material slots (cuero_juegos order for 0-5, then the mail and the surcoat's border)
LEATHER, TRIM, METAL, LEATHER2, PADDED, WOOL, MAIL, BORDER = range(8)
TONE = ((0.215, 0.140, 0.092), (0.120, 0.088, 0.066))       # hers (guerrero_oso.TONE[0]) and a darker one for boots and straps
WOOL_COL, BORDER_COL, PADDED_COL = (0.12, 0.20, 0.32), (0.62, 0.55, 0.40), (0.20, 0.21, 0.17)   # her blue wool, ochre border, olive-grey linen (oatmeal 0.60 and tan 0.38 read as bare legs)
MAIL_COL = (0.52, 0.53, 0.56)     # (fl.MAIL_MAT 0.24 read as black leather on the man's sleeves)
RINGS = dict(n=6, px=2048, tilt=0.25, rep=10.0, nor=1.7, hole=0.05, lit=(0.30, 0.70), smooth=(0.18, 0.55))   # rings a tile, tile px, wire tilt;
# 8 rings a tile at rep 15 (8 mm) and glossy wire read as smooth grey metal from afar (reviewer 2026-12-09): 6 a tile at rep 10
# (17 mm, game-readable), black holes, wire smoothness kept low so the rings scatter light instead of one sheen

# ------------------------------------------------------------------ his cut: heights in bust heights over the crotch (cl.Ctx.torso)
SHIRT_LOW = 0.95            # the gambeson's body starts here (under the hauberk; only the collar and sleeves show)
SHIRT_COLLAR = 0.034        # m over the neck's base: the gambeson's stand collar over the mail
MAIL_EASE = 0.0115          # m: hauberk body over the gambeson (5.8 mm clung like latex over pecs and abs, reviewer 2026-12-09)
MAIL_COLLAR = 0.006         # m over the neck's base: the hauberk's neck (under the gambeson collar's top)
MAIL_SLEEVE_EASE = 0.0082   # over the quilted sleeves' creases (4.2 mm deep)
SLEEVES = (0.80, 0.80)      # gambeson sleeves end (forearm share), under the gloves
SURCOAT = dict(v=(1.24, 1.42, 0.060), nape=0.070, arm=0.22, ease=0.0160, border=0.009)
COIF = dict(front=1.10, back=1.13, rise=0.30, aw=0.19, x=0.40, ease=0.0225, roll=0.016, roll_w=0.032, edge=0.007, fold=0.0016, pitch=0.022,
            top_fade=0.012)    # a round mantle: the hem rises as (|x| / aw)^2 to the shoulder (out 0.30 over 0.10 m read as a V bib);
                               # the roll's folds fade out top_fade m under the neck edge (they toothed it)
OVER_BELT = 0.003           # m: hauberk and surcoat hems stop this far over the belt's top edge
PAULDRON = dict(r=0.075, drop=0.018, lens=(0.190, 0.150, 0.110, 0.070), zig=(5, 0.008, "pluma"), ease=0.025, step=0.0042, rachis=False, studs=3,
                flare=0.016)     # the lames bell out toward their hem: laid flat on the arm they still read as a sleeve
PAULDRON_PAIR = dict(PAULDRON, lens=(0.175, 0.130, 0.085))
# a cap over the shoulder, the lames on the arm's top half only: r 0.040-0.052 with drop 0.034-0.046 wrapped the upper arm in bands
# (read as bracelets / a leather sleeve, reviewer 2026-12-09 twice)
TROUSERS = dict(top=0.160, in_=-0.62, out=-0.62)
EASE_TROUSERS = 0.0050
QUILT = (12, 0.0050)        # padded trousers: channels round the leg, depth (m) (1.6 and 3.2 mm read as tights)
WAIST_TUCK, HIP_ROOM = hm_.WAIST_TUCK, hm_.HIP_ROOM
SKIRT_TOP_DROP = 0.3        # the skirts start this share of the belt's width under its top (inside the belt)
MAIL_SKIRT = dict(hem=0.300, ease=(0.0050, 0.011), flare=0.04,   # 0.205 read as a grey miniskirt without the surcoat
                  folds=(7.0, 0.006), mats=(MAIL, MAIL), band=(0, 0))
SURCOAT_SKIRT = {"larga": dict(hem=0.340, ease=(0.0115, 0.024), flare=0.045, folds=(9.0, 0.014), mats=(WOOL, BORDER), band=(2, 0)),   # seated it lies on the lap: 0.40 / 0.09 stood past the knee like a tube; thigh share 0.55 let the thighs through
                 "corta": dict(hem=0.140, ease=(0.0115, 0.024), flare=0.09, folds=(9.0, 0.012), mats=(WOOL, BORDER), band=(2, 0))}
# (band columns on the slit's edges read as cardboard flaps at the step, reviewer 2026-12-09: the hem keeps its border)
FOLLOW_SIDE = 0.45          # thigh share taken off the skirts' sides (sin^2 of the angle): seated, the sides hang down beside the thigh
                            # instead of wrapping it in a horizontal tube (front 0.9, back 0.8 as cj.FOLLOW)
SLIT = dict(front=(0.04, 0.30), back=(0.04, 0.13), start=0.22)    # rad: overlap at the belt, half opening at the hem; the slit opens from
# `start` of the skirt's drop (~ the crotch) down: the riding slit of a surcoat. 0.13 in front read as one board over the lap seated
OVER_HALF = 0.0030          # m: the right half lies over the left one where they overlap
BOOT_TOP = 0.52             # her heights, carried by leg_z
STRAPPED = dict(top=0.36, tab=0.045, straps=(0.25, 0.14), cuff=0.05)
BOOT_MATS = (LEATHER2, LEATHER)
EASE_BOOT = 0.0090
EASE_GLOVE = 0.0076         # over the quilted sleeve's wrist creases (the halcon's bracer number)
TRIS = dict(chest=30000, arms=9000, legs=24000, feet=9000)
SIDELESS = dict(w=0.100, h=(0.45, 1.00), a=0.085)          # m half width of the flank opening at the armhole, bust heights where it closes/opens, |x| it starts
BALDRIC = dict(c=0.70, tilt=0.70, w=0.040, buckle=0.30)    # bust heights of the centre, rad from level, m wide, run share of the buckle
CROSS = dict(c=0.78, up=0.85, side=0.62, w=0.040)         # the surcoat's cross (border wool): centre, vertical and side arcs (rad)
MAIL_BACK = dict(s0=0.86, over=-0.002)                      # mail on the back of the leather glove: from s0 of the forearm, m over the hand bone

CHESTS = {"sv_almofar": dict(surcoat=True, coif=True, pauldron=None, sleeve=0.40),
          "sv_hombrera": dict(surcoat=True, coif=False, pauldron="der", sleeve=-0.05),
          "cota_almofar": dict(surcoat=False, coif=True, pauldron="dos", sleeve=0.40),
          "sv_dos": dict(surcoat=True, coif=False, pauldron="dos", sleeve=0.40),
          "sv_tahali": dict(surcoat=True, coif=False, pauldron="izq", sleeve=0.40, baldric=True),
          "sv_cruz": dict(surcoat=True, coif=False, pauldron="der", sleeve=0.40, cross=True),
          "cota_tahali": dict(surcoat=False, coif=False, pauldron="dos", sleeve=-0.05, baldric=True),
          "sv_abierta": dict(surcoat=True, coif=True, pauldron="dos", sleeve=-0.05, sideless=True)}
LEGS = {"calzas_larga": dict(mail=True, surcoat="larga", pouch=True), "acolchado_corta": dict(mail=False, surcoat="corta", pouch=False),
        "calzas_sola": dict(mail=True, surcoat=None, pouch=False), "calzas_corta": dict(mail=True, surcoat="corta", pouch=True),
        "acolchado_sola": dict(mail=False, surcoat=None, pouch=True), "acolchado_larga": dict(mail=False, surcoat="larga", pouch=False)}
ARMS = ("cuero", "malla")
FEET = ("alta", "corta")
LOOKS = (("sv_almofar", "cuero", "calzas_larga", "alta"), ("sv_hombrera", "malla", "acolchado_corta", "corta"),
         ("cota_almofar", "cuero", "calzas_sola", "alta"), ("sv_dos", "malla", "calzas_larga", "corta"),
         ("sv_cruz", "cuero", "calzas_corta", "alta"), ("cota_tahali", "malla", "acolchado_sola", "corta"),
         ("sv_tahali", "malla", "calzas_larga", "corta"), ("sv_abierta", "cuero", "acolchado_larga", "corta"))    # every seed its own chest (pairs read alike)
LABELS_ES = dict(sv_almofar="sobreveste, almófar", sv_hombrera="sobreveste, hombrera", cota_almofar="cota sola, almófar, 2 hombreras",
                 sv_dos="sobreveste, 2 hombreras", sv_tahali="sobreveste, tahalí, hombrera izq.", sv_cruz="sobreveste con cruz, hombrera der.",
                 cota_tahali="cota sola, tahalí, 2 hombreras", sv_abierta="sobreveste abierta, almófar, 2 hombreras",
                 cuero="guantes de cuero", malla="guantes de cuero con malla",
                 calzas_larga="calzas de malla, larga", acolchado_corta="acolchado, corta", calzas_sola="calzas de malla",
                 calzas_corta="calzas de malla, corta", acolchado_sola="acolchado", acolchado_larga="acolchado, larga",
                 alta="bota alta", corta="bota corta")
for _c, _a, _l, _f in LOOKS:       # a chest with a surcoat goes with its skirt, and without one with none
    assert CHESTS[_c]["surcoat"] == (LEGS[_l]["surcoat"] is not None), (_c, _l)


def look(k):
    c, a, l_, f = LOOKS[k % len(LOOKS)]
    return dict(k=k % len(LOOKS), chest=c, arms=a, legs=l_, feet=f)


def label_es(c):
    return "s%d: %s / %s / %s / %s" % (c["k"], LABELS_ES[c["chest"]], LABELS_ES[c["arms"]], LABELS_ES[c["legs"]], LABELS_ES[c["feet"]])


# ------------------------------------------------------------------ materials (cj.piece takes them from cj.mats)

def mats(_name=None):
    import armadura_peto_placas as pp
    import armadura_tela as at
    import adornos
    import cuero_juegos as cj
    import cuero_ligero as cl
    import femenina_piernas as fl
    import guerrero_oso as go
    L = dict(adornos.LEATHER, **dict(cl.GRAIN, grain=5.5, nor=1.9, rough=(0.58, 0.95)))       # hers
    wool = dict(at.DECOR_BORDE, emit=0.0, src="poly_wool_herringbone", rep=3.0, nor=2.0, mix=0.8, grain=4.0, rough=(0.7, 1.0))
    iron = go.iron_maps("oso_hierro", go.IRON, (0.36, 0.70), 8)
    ring = ring_maps("malla_oso_m_anillos6")
    return [pp.pbr_mat("guerrero_cuero", dict(L, col=TONE[0])),
            pp.pbr_mat("guerrero_cuero_ribete", dict(L, col=tuple(c * 0.5 for c in TONE[0]), nor=1.4, mix=0.5)),
            pp.pbr_mat("guerrero_hierro", dict(pp.SOFT["acero"], col=go.IRON, maps=iron, rep=1 / go.IRON_TILE, nor=0.45)),
            pp.pbr_mat("guerrero_cuero2", dict(L, col=TONE[1])),
            pp.pbr_mat("guerrero_acolchado", dict(at.DECOR_BORDE, col=PADDED_COL, emit=0.0, **cj.LINEN), sheen=0.3),
            pp.pbr_mat("guerrero_lana", dict(wool, col=WOOL_COL), sheen=0.3),
            pp.pbr_mat("guerrero_malla", dict(fl.MAIL_MAT, col=MAIL_COL, maps=ring, rep=RINGS["rep"], nor=RINGS["nor"], emit=0.0)),
            pp.pbr_mat("guerrero_lana_ribete", dict(wool, col=BORDER_COL), sheen=0.3)]


def ring_maps(name):
    """fl.mail_maps' 4-in-1 rings (torus height field per ring) with RINGS' contrast, cached in pp.MAPS under name."""
    import armadura_peto_placas as pp
    out = {q: os.path.join(pp.MAPS, "%s_%s.png" % (name, q)) for q in ("base", "ms", "nor")}
    if all(os.path.exists(x) for x in out.values()):
        return out
    R_ = RINGS
    nr, n, tilt = R_["n"], R_["px"], R_["tilt"]
    px = n / nr
    R, wr = 0.47 * px, 0.12 * px
    y, x = np.mgrid[0:n, 0:n] + 0.5
    h = np.zeros((n, n))
    for j in range(2 * nr):
        cy, sg = (j + 0.5) * px / 2, 1 if j % 2 else -1
        for i in range(nr):
            cx = (i + 0.5 + 0.5 * (j % 2)) * px
            dx = (x - cx + n / 2) % n - n / 2
            dy = (y - cy + n / 2) % n - n / 2
            t = wr * wr - (np.hypot(dx, dy) - R) ** 2
            h = np.maximum(h, np.where(t > 0, np.sqrt(np.maximum(t, 0)) + tilt * wr * (1 + sg * dx / R), 0.0))
    k = h / h.max()
    os.makedirs(pp.MAPS, exist_ok=True)
    lo, hi = R_["lit"]
    lit = np.where(k > 0, lo + (hi - lo) * k ** 0.7, R_["hole"])[..., None]
    pp._save(np.dstack([np.array(MAIL_COL) * lit / hi, np.ones((n, n))]), (n, n), out["base"], True)
    s0, s1 = R_["smooth"]
    pp._save(np.dstack([np.where(k > 0, 1.0, 0.0)] * 3 + [np.where(k > 0, s0 + (s1 - s0) * k, 0.02)]), (n, n), out["ms"], False)
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2
    nv = np.dstack([-gx, -gy, np.ones((n, n))])
    nv /= np.linalg.norm(nv, axis=2, keepdims=True)
    pp._save(np.dstack([0.5 * nv + 0.5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def cut_mantle(C, S):
    """The coif lowered: a round mantle from the neck's roll to a hem that dips in front and rises to the shoulder (no V)."""
    import cuero_ligero as cl

    def d(P, w):
        a, h, bt = C.torso(P)
        nH = C.M["nipH"]
        lo = cl.lerp(S["front"], S["back"], bt) + S["rise"] * np.clip(a / S["aw"], 0, 1) ** 2
        dd = np.minimum((h - lo) * nH, (S["top"] - h) * nH)
        return cl.no_limbs(np.minimum(dd, S["x"] - a), w, 0.25)
    return d


# ------------------------------------------------------------------ builders

def cut_hauberk(C, top_m, bot):
    """The hauberk's body: cj.cut_shirt from bot (bust heights) up to top_m over the neck's base."""
    import cuero_juegos as cj
    return cj.cut_shirt(C, dict(bot=bot, front=bot, collar=top_m))


def chest(ctx, cfg, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    nH = C.M["nipH"]
    bot = (cj.BELT_H + cj.BELT_W / 2 + OVER_BELT) / nH
    gamb = cj.shirt_layer(C, skin, NP, dict(bot=SHIRT_LOW, front=SHIRT_LOW, collar=SHIRT_COLLAR), 0.0035)
    sleeves = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=SLEEVES, arm=cj.SLEEVE_ARM)), cj.EASE_SLEEVE, NP, trim=0, mats=(PADDED, PADDED),
                       extra=cj.sleeve_creases(C, SLEEVES))
    mail = cj.layer(skin, C, cut_hauberk(C, MAIL_COLLAR, bot), MAIL_EASE, NP, torso=True, split=False, trim=0, mats=(MAIL, MAIL))
    msl = cj.layer(skin, C, cj.cut_sleeve(C, dict(s1=(cfg["sleeve"],) * 2, arm=cj.SLEEVE_ARM)), MAIL_SLEEVE_EASE, NP, trim=0, mats=(MAIL, MAIL))
    layers, decos = [gamb, sleeves, mail, msl], []
    if cfg["surcoat"]:
        S = SURCOAT
        cut = cl.cut_vest(C, dict(v=S["v"], nape=S["nape"], bot=bot, arm=S["arm"]))
        if cfg.get("sideless"):     # the sideless surcoat: the flanks open from the armhole down to the waist, the mail shows
            O, vest = SIDELESS, cut

            def cut(P, w, vest=vest, O=O):
                a, h, _ = C.torso(P)
                f = -P[:, 1] - C.M["hipf"]
                wo = O["w"] * bf.smoothstep(O["h"][0], O["h"][1], h)
                return np.minimum(vest(P, w), np.maximum(np.abs(f) - wo, O["a"] - a))
        sc = cj.layer(skin, C, cut, S["ease"], NP, torso=True, split=False, trim=0, mats=(WOOL, WOOL))
        layers.append(sc)
        decos.append(cj.edging(sc, S["border"], BORDER))
    yc, sc = -C.M["hipf"], layers[-1] if cfg["surcoat"] else mail       # the baldric and the cross lie on the outer cloth
    if cfg.get("baldric"):      # a leather baldric from the right breast down to the left hip, its buckle on the chest
        B = BALDRIC
        D = cl.Deco(sc)
        ax = (math.sin(B["tilt"]), 0.0, math.cos(B["tilt"]))
        runs = [r for r in D.ring((0.0, yc, C.z(B["c"])), ax, n=120) if len(r[0]) > 3]
        for run, closed in runs:
            D.strap(run, closed, B["w"], LEATHER2, t=cj.BELT_T)
        run = max(runs, key=lambda r: len(r[0]))[0]
        D.buckle(run[int(B["buckle"] * (len(run) - 1))], 0.034, B["w"] + 0.004, METAL, z=cj.BELT_T - 0.0006)
        decos.append(D)
    if cfg.get("cross"):        # a cross of the border wool on the breast: the set's badge
        X = CROSS
        D = cl.Deco(sc)
        c = (0.0, yc, C.z(X["c"]))
        for run, closed in D.ring(c, (1, 0, 0), -X["up"], X["up"] * 0.8, 40):
            D.strap(run, closed, X["w"], BORDER, t=0.0016)
        for run, closed in D.ring(c, (0, 0, 1), -X["side"], X["side"], 40):
            D.strap(run, closed, X["w"], BORDER, t=0.0024)     # (over the upright where they cross: no z-fighting)
        decos.append(D)
    if cfg["coif"]:     # the coif pushed back: a mail cape on the shoulders, its folded hood a roll round the neck
        W = dict(COIF, top=(C.B["Neck"][2] + 0.040 - C.M["crotch"]) / nH)

        def roll(G, W=W):
            a, h, bt = C.torso(G)
            z = C.z(W["top"])
            fade = 1 - bf.smoothstep(z - 2 * W["top_fade"], z - W["top_fade"], G[:, 2])
            return (W["roll"] * np.exp(-((G[:, 2] - (z - W["roll_w"] * 0.6)) / W["roll_w"]) ** 2)
                    + fade * W["fold"] * np.sin((G[:, 2] - z) / W["pitch"] * 2 * math.pi + 2.2 * np.sin(np.arctan2(G[:, 0], -G[:, 1]) * 2)))
        Lc = cj.layer(skin, C, cut_mantle(C, W), W["ease"], NP, trim=0, extra=roll, mats=(MAIL, MAIL))     # Even: the edges run smooth
        layers.append(Lc)
        decos.append(cj.edging(Lc, W["edge"], LEATHER2))     # a leather binding: the mail's edge reads against the mail under it
    sides = {"der": (-1,), "izq": (1,), "dos": (1, -1)}.get(cfg["pauldron"], ())
    for s in sides:
        S = dict(PAULDRON if len(sides) == 1 else PAULDRON_PAIR, side=s,
                 stud=lambda D, run: [D.stud(i, 0.0040, 0.0026, METAL) for i in run])
        a, b = cj.shoulder(C, skin, NP, S)
        layers += a
        decos += b
    return cj.piece("malla_pecho_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def arms(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin = ctx.C, ctx.skin
    NP = bf.vnormals(skin.P0, skin.T)
    decos = []
    if kind == "cuero":     # leather gloves with a flared gauntlet cuff of the dark leather, a strap round the wrist
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.56)), EASE_GLOVE, NP, mats=(LEATHER, TRIM), sharp=True)
        cuff = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.36, s1=0.70, zig=(5, 0.020, "pico"))), EASE_GLOVE + 0.0045, NP,
                        mats=(LEATHER2, TRIM), sharp=True, extra=lambda G: 0.006 * bf.smoothstep(0.62, 0.36, (np.abs(G[:, 0]) - C.B["LowerArm"][0]) / (C.B["Hand"][0] - C.B["LowerArm"][0])))
        layers = [gl, cuff]
        Dg = cl.Deco(gl)
        for s in (1, -1):
            cj.knuckles(Dg, C, s)
        decos.append(Dg)
    else:                   # leather gloves with mail sewn on the back of the hand, a leather cuff and a strap at the wrist
        # (whole mail mittens read as smooth metal, reviewer 2026-12-09)
        gl = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.66)), EASE_GLOVE, NP, mats=(LEATHER, TRIM), sharp=True)
        H = C.B["Hand"]
        base = cj.cut_arm(C, dict(side=0, s0=MAIL_BACK["s0"], fingers=False))
        back = cj.layer(skin, C, lambda P, w: np.minimum(base(P, w), P[:, 2] - H[2] - MAIL_BACK["over"]), EASE_GLOVE + 0.0030, NP,
                        mats=(MAIL, MAIL), trim=0)
        cuff = cj.layer(skin, C, cj.cut_arm(C, dict(side=0, s0=0.48, s1=0.74)), EASE_GLOVE + 0.0040, NP, mats=(LEATHER2, TRIM), sharp=True)
        layers = [gl, back, cuff]
        D = cl.Deco(cuff)
        for s in (1, -1):
            c, ax = cl.limb_point(C, "LowerArm", "Hand", 0.64, s)
            cl.belt(D, c, ax, 0.012, LEATHER2, METAL, buckle_at=0.75 if s < 0 else 0.25, size=(0.016, 0.018), n=40, reach=0.08)
        decos.append(D)
    return cj.piece("malla_guantes_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)


def skirt_half(C, skin, tr, hmap, top, hem_z, S, side, bottom):
    """One half of a skirt slit front and back (left t > 0, right t < 0): overlapping at the belt, opening to the hem."""
    import cuero_juegos as cj
    import banador_f as bf
    (f0, f1), (b0, b1) = SLIT["front"], SLIT["back"]
    low_ = cj.BELT_W * SKIRT_TOP_DROP + 0.003
    v0 = max(SLIT["start"], (top - low_ - C.M["crotch"]) / max(top - low_ - hem_z, 1e-6))     # a short skirt opens from the crotch, not over it

    def span(v):
        s = bf.smoothstep(v0, 1.0, v)
        gf, gb = -f0 + (f0 + f1) * s, -b0 + (b0 + b1) * s
        return (gf, math.pi - gb) if side > 0 else (-math.pi + gb, -gf)
    more = OVER_HALF if side < 0 else 0.0
    low = cj.BELT_W * SKIRT_TOP_DROP + 0.003
    return cj.sheet(C, skin, tr, hmap, dict(bottom=bottom, span=span, top=top - low, drop0=low, hem=lambda t: hem_z,
                                            nu=41, nv=22, ease=(S["ease"][0] + more, S["ease"][1] + more), flare=S["flare"],
                                            folds=S["folds"], mats=S["mats"], band=S["band"], closed=False,
                                            follow=lambda T: cj.lerp(cj.FOLLOW[0], cj.FOLLOW[1], (1 - np.cos(T)) / 2) - FOLLOW_SIDE * np.sin(T) ** 2))


def legs(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    import banador_f as bf
    C, skin, M = ctx.C, ctx.skin, ctx.C.M
    cfg = LEGS[kind]
    NP = bf.vnormals(skin.P0, skin.T)
    cz, yc = M["crotch"], -M["hipf"]
    crease = lambda G: (HIP_ROOM * bf.smoothstep(cz - 0.05, cz, G[:, 2]) * (1 - bf.smoothstep(cz + 0.055, cz + 0.075, G[:, 2]))   # noqa: E731
                        * bf.smoothstep(0.0, 0.04, yc - G[:, 1])
                        - WAIST_TUCK * bf.smoothstep(cz + 0.095, cz + 0.105, G[:, 2]))
    if cfg["mail"]:
        extra, mats = crease, (MAIL, MAIL)
    else:       # quilted channels down the leg, fading out at the waist under the belt
        n, dep = QUILT
        extra = lambda G: crease(G) + dep * np.abs(np.sin(cj.leg_ang(C, G) * n / 2)) * (1 - bf.smoothstep(cz + 0.02, cz + 0.06, G[:, 2]))  # noqa: E731
        mats = (PADDED, PADDED)
    tr = cj.layer(skin, C, cl.cut_shorts(C, TROUSERS), EASE_TROUSERS, NP, torso=True, seams=(), trim=0, mats=mats, extra=extra)
    layers, decos = [tr], []
    D = cl.Deco(tr)
    c = np.array([0.0, -M["hipf"], M["crotch"] + cj.BELT_H])
    runs = D.ring(c, (0, 0, 1), n=96)
    for run, closed in runs:
        D.strap(run, closed, cj.BELT_W, LEATHER, t=cj.BELT_T)
    run = max(runs, key=lambda r: len(r[0]))[0]
    n_ = len(run) - 1
    D.buckle(run[n_ // 2], 0.040, cj.BELT_W + 0.004, METAL, z=cj.BELT_T - 0.0006)
    if cfg["pouch"]:
        cj.pouch(D, run[int(0.71 * n_)], 0.062, 0.072, 0.030, LEATHER2, LEATHER, METAL)
    decos.append(D)
    top = M["crotch"] + cj.BELT_H + cj.BELT_W * 0.5
    bottom = cz - SURCOAT_SKIRT["larga"]["hem"] - 0.05      # (sheet's `bottom` must be the map's: it remakes the map per key)
    hmap = cj.hang_map(C, skin, top, bottom, tr)
    for side in (1, -1):
        decos.append(skirt_half(C, skin, tr, hmap, top, cz - MAIL_SKIRT["hem"], MAIL_SKIRT, side, bottom))
    if cfg["surcoat"]:
        S = SURCOAT_SKIRT[cfg["surcoat"]]
        for side in (1, -1):
            decos.append(skirt_half(C, skin, tr, hmap, top, cz - S["hem"], S, side, bottom))
    ob = cj.piece("malla_piernas_m", SSET, ctx.body, ctx.rig, skin, layers, decos, keys)
    n = len(ob.data.vertices)       # the parts for sit_key: cj.piece puts the decorations' vertices last, in order
    part = np.zeros(n, np.float32)
    off = n - sum(len(D.v) for D in decos if D.v)
    for k, D in enumerate([D for D in decos if D.v]):
        part[off:off + len(D.v)] = 0 if k == 0 else 2 if k <= 2 else 1       # 0 belt, 2 mail skirt, 1 surcoat skirt
        off += len(D.v)
    ob.data.attributes.new("parte", "FLOAT", "POINT").data.foreach_set("value", part)
    ob["_sobreveste"] = bool(cfg["surcoat"])
    return ob


def sit_key(ctx, ob):
    """Key `Sentada` (Unity drives it seated): the outer skirt laid over the lap by cloth length (taller.sentada.sit_march), the
    mail skirt under it riding on it. Skinning alone left the long surcoat a board, then a tube round the thigh (reviewer 2026-12-09).
    After lighten (cj.recover wants every key of the piece on the body too); `parte` from legs()."""
    from taller import contexto, sentada
    assert "parte" in ob.data.attributes, "lighten dropped the parts: sit_key needs them"
    skirt, riders = (1, (2,)) if ob["_sobreveste"] else (2, ())
    sentada.sit_march(ob, ctx.body, ctx.rig, ctx.skin, skirt, riders, (), pose=contexto.poses("m")["sentada"])
    ob.data.attributes.remove(ob.data.attributes["parte"])
    del ob["_sobreveste"]


def feet(ctx, kind, keys):
    import cuero_juegos as cj
    import cuero_ligero as cl
    from taller import comunes
    C, skin = ctx.C, ctx.skin
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))      # noqa: E731
    if kind == "alta":
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(BOOT_TOP)), straps=((u(0.13), 0.016), (u(0.40), 0.018)), cuff=0,
                                                  mats=BOOT_MATS, ease=EASE_BOOT))
    else:
        S = STRAPPED
        layers, Db = cl.boots_parts(C, skin, dict(cut=dict(top=u(S["top"]), tab=S["tab"]), straps=tuple((u(z), 0.018) for z in S["straps"]),
                                                  cuff=S["cuff"], mats=BOOT_MATS, ease=EASE_BOOT))
    return cj.piece("malla_botas_m", SSET, ctx.body, ctx.rig, skin, layers, Db, keys)


# ------------------------------------------------------------------ assembling

def build(ctx, slot, kind, keys, light=True):
    import cuero_juegos as cj
    import cuero_ligero as cl
    cl.RARITY = "Epico"         # (cl.assemble writes SET[RARITY]; the props are set right below)
    cj.TRIM[0] = 0.006
    cj.mats = mats              # this set's materials for cj.piece
    fn = dict(chest=chest, arms=arms, legs=legs, feet=feet)[slot]
    ob = fn(ctx, CHESTS[kind] if slot == "chest" else kind, keys)
    ob.name = ob.data.name = "malla_%s_m_%s" % (dict(chest="pecho", arms="guantes", legs="piernas", feet="botas")[slot], kind)
    if light:
        hm_.lighten(ctx, ob, TRIS[slot], cover=slot != "arms")
    nk = hm_.null_key(ctx.body)
    if keys and nk:
        hm_.settle(ob, nk)
    if slot == "legs":
        sit_key(ctx, ob)
    ob["rareza"], ob["juego"], ob["material"], ob["peso"], ob["variantes"] = RARITY, SETNAME, "Malla", "Malla", len(LOOKS)
    ob.data.calc_loop_triangles()
    print("FINAL %s: %d triangulos, %d vertices, claves %s" % (ob.name, len(ob.data.loop_triangles), len(ob.data.vertices),
                                                                [k.name for k in ob.data.shape_keys.key_blocks[1:]] if ob.data.shape_keys else []))
    sys.stdout.flush()
    return ob


DETAIL_VIEWS = (("c_pecho", "abajo", 10, 0.78, 0.30), ("c_hombrera", "abajo", 55, 0.78, 0.28), ("c_espalda", "abajo", 180, 0.72, 0.36),
                ("c_cinto", "abajo", 30, 0.55, 0.32), ("c_guante", "guardia", 40, 0.74, 0.34), ("c_bota", "abajo", 30, 0.22, 0.30))
MAIN_VIEWS = tuple(v for v in hm_.MAIN_VIEWS if not v[0].startswith("b70"))      # (the man has no bust: b100 = heavy + muscled)
PAIR_VIEWS = hm_.PAIR_VIEWS
QUICK = hm_.QUICK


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
    ctx.body.hide_render = False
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
    return {o.name[len("malla_"):].replace("_m_", "_"): o for o in ctx.pieces if o.name.startswith("malla_") and "_m_" in o.name}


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
    obs = {}
    seeds = [int(a[5:]) for a in args if a.startswith("seed=")]
    want = [look(s) for s in seeds] if seeds else [look(0)] if quick else [look(k) for k in range(len(LOOKS))]
    for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
        for kind in dict.fromkeys(c[slot] for c in want):
            obs["%s_%s" % (name, kind)] = build(ctx, slot, kind, keys, light=not quick)
    ctx.pieces = list(obs.values())
    if quick:
        if "sin_hojas" not in args:
            tiles(ctx, obs, True) if not seeds else quick_seed_tiles(ctx, obs, want)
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


def quick_seed_tiles(ctx, obs, want):
    import custodia_sanador_m as cm
    from taller import entrega
    os.makedirs(TILES, exist_ok=True)
    cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False
    for c in want:
        wear(ctx, obs, c)
        for nm, rz in PAIR_VIEWS:
            entrega.toma(ctx, os.path.join(TILES, "r%d_%s.png" % (c["k"], nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
        entrega.toma(ctx, os.path.join(TILES, "r%d_sentada.png" % c["k"]), 35, 0.46, 1.05, PAIR_PX, pose="sentada", altura=HEIGHT)
        entrega.toma(ctx, os.path.join(TILES, "r%d_cerca.png" % c["k"]), 20, 0.78, 0.36, PAIR_PX, pose="abajo", altura=HEIGHT)


def export_piece(objname, outname):
    hm_.KIT = KIT
    hm_.export_piece(objname, outname)


def export_all():
    for k in range(len(LOOKS)):
        c = look(k)
        for slot, name in (("chest", "pecho"), ("arms", "guantes"), ("legs", "piernas"), ("feet", "botas")):
            export_piece("malla_%s_m_%s" % (name, c[slot]), "malla_%s_oso_s%d_m" % (name, k))
    os.makedirs(MAPS, exist_ok=True)        # the maps the FBX's materials read, next to them
    src = os.path.join(OUT, "texturas")
    for f in os.listdir(src):
        if f.startswith(("guerrero_cuero", "guerrero_hierro", "guerrero_acolchado", "guerrero_lana", "guerrero_malla", "malla_oso_m_anillos", "oso_hierro_")):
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


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
