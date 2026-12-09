"""Rare cloth set "de la Custodia" (Healer), MAN, composed only from the pieces library (taller/, TALLER.md 7h). Replaces the v3 script
custodia_sanador_m.py (kept: reference, and the sheets' civil trousers and hair come from it).

    blender -b --factory-startup --threads 2 --python custodia_taller_m.py -- [puerta] [semilla=N] [sin_hojas] [sin_exportar]
        puerta      quick gate: the 8 sheet seeds seated, the face and b100 (3/4), tiles only (no kit, no FBX)
        semilla=N   build only seed N and save salida/Armaduras/custodia_mt_s<N>.blend: what the bench measures
        default     the 8 sheet seeds: tiles, kit .blend, FBX (pecho/piernas per seed, guantes/botas once)
Pieces: tela.tabardo (Custodia bodice + cream corselet + front and back tabard with the Seven Lamps), muceta (gold border) on that bodice,
manga, falda_tunica (long / ankle habit), comunes.cinto (over corselet and yoke), colgante (book, lantern, censer), tela.munequeras (gold),
comunes.botas_rodillera (the Custodia's gold), tela.pechera_cs (gold collar cord and flames, corselet cords, filigree and flame), and per seed
tela.estola in the accent colour over the tabard, or comunes.medallon (not under a mozzetta), or neither.
Everything is white linen and gold; a seed changes the tabard/mozzetta/stole accent colour.
Sheets: `python custodia_taller_m.py hojas` (Pillow, no Blender) -> docs/galeria/personajes/sanador_custodia/custodia_mt*.png
"""
import itertools
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_custodia_mt")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "sanador_custodia")
KIT = os.path.join(OUT, "custodia_mt.blend")
PREFIX, RARITY, SETNAME = "custodia_", "Raro", "de la Custodia"
SHEET_PX, DETAIL_PX, PAIR_PX, GATE_PX = 600, 1200, 520, 600
HEIGHT = 1.80                                          # m: his height (view pivots and ortho are fractions of it)

# ------------------------------------------------------------------ seeds
DRESSES = ("long", "ankle")                            # the habit: mid-calf or ankle
SLITS = ("open", "closed")
TABARDS = ("knee", "long")                             # front + back tabard: to the knee or to the shin
MANTLES = ("mozzetta", "none")
SLEEVES = ("bell", "detached")                         # the woman's bell sleeves, or detached ones
CARRIES = ("book_lantern", "book_censer", "lantern", "book")
ACCENTS = ("white_gold", "sky", "sage", "wine")        # tabard and mozzetta cloth (cs.ACCENT_NAMES): a seed changes colour, never material
ADORNS = ("stole", "medallion", "none")               # over the gold chest (always): an accent stole, a flame medallion, or nothing more
COMBOS = [c for c in itertools.product(DRESSES, SLITS, TABARDS, MANTLES, SLEEVES, CARRIES, ACCENTS, ADORNS)
          if not (c[3] == "mozzetta" and c[7] == "medallion")]      # the mozzetta covers the upper chest: no medallion under it
SEEDS = len(COMBOS)
HANGINGS = dict(book_lantern=("libro", "farol"), book_censer=("libro", "incensario"), lantern=("farol",), book=("libro",))
KEYS = ("dress", "slits", "tabard", "mantle", "sleeves", "carry", "accent", "adorn")
LABELS_ES = dict(dress=dict(long="hábito largo", ankle="hábito al tobillo"), slits=dict(open="con tajos", closed="cerrado"),
                 tabard=dict(knee="tabardo a la rodilla", long="tabardo largo"), mantle=dict(mozzetta="muceta", none="sin muceta"),
                 sleeves=dict(bell="campana", detached="mangas sueltas"),
                 carry=dict(book_lantern="libro y farol", book_censer="libro e incensario", lantern="farol", book="devocionario"),
                 accent=dict(white_gold="blanco y oro", sky="celeste", sage="salvia", wine="vino"),
                 adorn=dict(stole="estola", medallion="medallón", none="solo pechera"))
SHEET_TARGETS = (("long", "open", "knee", "mozzetta", "bell", "book_lantern", "white_gold", "stole"),
                 ("ankle", "open", "long", "none", "bell", "book_censer", "sky", "medallion"),
                 ("long", "closed", "long", "mozzetta", "detached", "book", "wine", "stole"),
                 ("ankle", "closed", "knee", "mozzetta", "bell", "lantern", "sage", "none"),
                 ("long", "open", "long", "none", "detached", "book_censer", "white_gold", "medallion"),
                 ("ankle", "open", "knee", "none", "bell", "book_lantern", "wine", "stole"),
                 ("long", "open", "knee", "mozzetta", "detached", "lantern", "sky", "stole"),
                 ("ankle", "closed", "long", "mozzetta", "bell", "book", "sage", "none"))
SHEET_SEEDS = tuple(COMBOS.index(t) for t in SHEET_TARGETS)
assert SHEET_SEEDS[0] == 0 and len(set(SHEET_SEEDS)) == 8


def variant(seed):
    return dict(zip(KEYS, COMBOS[seed % SEEDS]))


def label_es(seed, c):
    return "s%d: %s" % (seed, " / ".join(LABELS_ES[k][c[k]] for k in KEYS))


# ------------------------------------------------------------------ views (name, pose, yaw, pivot, ortho): fractions of his height
MAIN_VIEWS = (("frente", "abajo", 0, 0.56, 1.22), ("34", "abajo", 30, 0.56, 1.22), ("espalda", "abajo", 180, 0.56, 1.22), ("perfil", "abajo", 90, 0.56, 1.22),
              ("34izq", "abajo", -35, 0.56, 1.22), ("34atras", "abajo", 145, 0.56, 1.22), ("p_guardia", "guardia", 30, 0.56, 1.22),
              ("p_sentada", "sentada", 35, 0.46, 1.05))
DETAIL_VIEWS = (("det_pecho", 15, 0.755, 0.25, "muceta, corselete y ribetes de oro"), ("det_espalda", 165, 0.640, 0.32, "espalda y tabardo trasero"),
                ("det_cintura", -40, 0.540, 0.30, "cinto, libro y farol"), ("det_botas", 24, 0.250, 0.36, "ruedo de oro, botas y rodilleras"))
PAIR_VIEWS = (("f", 0), ("34", 30))
GATE_SIT = ("sentada", 35, 0.46, 1.05)
GATE_FACE = ("abajo", 15, 0.90, 0.24)                  # head and collar: is the face visible
GATE_B100 = ("abajo", 30, 0.56, 1.22)                  # the man's heavy key (pesada)
GATE_CHEST = ("abajo", 20, 0.74, 0.34)                 # the upper tunic's gold, stole and medallion up close
STOLE_OVER = ("tabard", "corselet", "corselet_cord", "filigree", "corselet_flame", "cinto", "hebilla", "bodice", "neck_piping", "collar_cord",
              "collar_flame", "sleeve", "sleeve_band")       # what the stole lies over in the merged chest


def tables():
    """Face-id tables into the Custodia's 26 slots (cs.mats()): the Peregrino's pieces (habit, sleeves, mozzetta, wrist bands) and the bench
    pieces (belt, hangings). White linen for the dyed cloth, gold for silver; the mozzetta's dyed cloth takes the tabard's accent."""
    import custodia_sanador as cs
    import peregrino_sanador as ps
    from taller.comunes import MAT
    ps_cs = {ps.LEA: cs.LEA, ps.EDGE: cs.EDGE, ps.SILVER: cs.GOLD, ps.LEA2: cs.LEA2, ps.LINEN: cs.LINEN, ps.SILK: cs.SILK,
             ps.SILVER_TRIM: cs.GOLD_TRIM, ps.GLASS: cs.GLASS, ps.BOOK_LEA: cs.BOOK_LEA, ps.PAPER: cs.PAPER, ps.LEAF: cs.GOLD,
             ps.EM_STOLE: cs.LINEN, ps.GLOVE_SILK: cs.GLOVE_SILK, ps.MOZ_BORDER: cs.GOLD_TRIM, ps.MOZ_EMBLEM: cs.GOLD, ps.DRESS_BAND: cs.GOLD_TRIM}
    for c in ps.COLOUR_NAMES:
        ps_cs.update({ps.DYED_SLOTS[c]: cs.LINEN, ps.FACING_SLOTS[c]: cs.LINEN_FACING, ps.HEM_SLOTS[c]: cs.GOLD_TRIM})
    ps_moz = {**ps_cs, **{ps.DYED_SLOTS[c]: cs.AC_WHITE_GOLD for c in ps.COLOUR_NAMES}}
    ps_stole = {**ps_cs, ps.EM_STOLE: cs.AC_WHITE_GOLD}       # the stole's face in the seed's accent cloth (plain: its lamp canvas is the Peregrino's)
    bench = {MAT["cuero"]: cs.LEA, MAT["oro"]: cs.GOLD, MAT["plata"]: cs.GOLD, MAT["cuero2"]: cs.LEA2, MAT["tela"]: cs.LINEN, MAT["papel"]: cs.PAPER,
             MAT["hoja"]: cs.GOLD, MAT["vidrio"]: cs.GLASS, MAT["tela2"]: cs.AC_WHITE_GOLD, MAT["hilo"]: cs.GOLD_TRIM}
    return ps_cs, ps_moz, bench, ps_stole


def seed_mats(base, accent):
    """The base slots (accent white_gold) with the seed's accent cloth and emblems in the white_gold slots."""
    import custodia_sanador as cs
    m = list(base)
    for slots in (cs.ACCENT_SLOTS, cs.EMBLEM_SLOTS, cs.EMBLEM_SMALL_SLOTS):
        m[slots["white_gold"]] = base[slots[accent]]
    return m


def compose(ctx, c, tb, mats):
    """The seed's chest and legs: library pieces only. Returns [chest_object, legs_object]."""
    import custodia_sanador as cs
    import peregrino_sanador as ps
    from taller import comunes, sentada, tela
    ps_cs, ps_moz, bench, ps_stole = tb
    falda = tela.falda_tunica(ctx, dress=c["dress"], slits=c["slits"] == "open")[0]
    falda.name = PREFIX + "piernas_m"
    comunes.remapear(falda, ps_cs)
    tab = tela.tabardo(ctx, kind=c["tabard"], sobre=falda)[0]     # over the habit, not inside it
    bodice, cors = tab.layers[0], tab.layers[1]
    cinto = comunes.cinto(ctx, sobre=[cors, falda.layers[0]])
    partes = [tab, tela.pechera_cs(ctx, bodice, cors, cuello=c["mantle"] != "mozzetta")[0]]
    if c["mantle"] == "mozzetta":
        moz = tela.muceta(ctx, bodice)[0]
        comunes.remapear(moz, ps_moz)
        partes.append(moz)
    manga = tela.manga(ctx, c["sleeves"])[0]
    comunes.remapear(manga, ps_cs)
    partes += [manga, cinto]
    partes += [comunes.colgante(ctx, k, cinto, hm=falda.hm) for k in HANGINGS[c["carry"]]]
    if c["adorn"] == "stole":
        est = tela.estola(ctx, bodice, sobre=(falda, tab), corta=True)[0]      # hangs over the habit and the tabard, to the upper hip
        comunes.remapear(est, ps_stole if c["accent"] != "white_gold" else {**ps_stole, ps.EM_STOLE: cs.GOLD_TRIM})     # white on white reads as nothing: gold cloth
        partes.append(est)
    elif c["adorn"] == "medallion":
        partes.append(comunes.medallon(ctx, bodice))
    pecho = comunes.unir(PREFIX + "pecho_m", partes, tabla=bench)
    obs = [comunes.armar(pecho, ctx, mats=mats, juego=True), comunes.armar(falda, ctx, mats=mats, juego=True)]
    comunes.sobre_cuerpo(obs[0], ctx)        # the man's heavy keys: shoulders and sleeve tops back out of the skin
    for partes in (("cape", "moz_trim", "moz_buttons"), ("stole", "fringe")):     # what lies on the bodice grows with it in the extremes
        comunes.montar(obs[0], partes, ("bodice",), ctx)
    comunes.sobre_cuerpo(obs[0], ctx, solo=("cape", "moz_trim", "moz_buttons"))     # ... and the mozzetta over the grown deltoid
    ctx.pieces = list(ctx.pieces) + obs        # set_pose drives both objects' keys
    comunes.encima_de(obs[0], ("tabard",), obs[1], ("skirt", "slit_rim", "hem_band", "front_band"), ctx)     # the tabard over the habit (two objects)
    if c["adorn"] == "stole":       # the short stole ends over the hip: it sits with the body; it lies over all under it
        comunes.encima_de(obs[0], ("stole", "fringe"), obs[0], STOLE_OVER, ctx)
        comunes.encima_de(obs[0], ("stole", "fringe"), obs[1], ("skirt", "slit_rim", "hem_band", "front_band"), ctx)
    elif c["adorn"] == "medallion":
        comunes.encima_de(obs[0], ("medallion", "medal_chain"), obs[0], ("bodice", "neck_piping", "collar_cord", "collar_flame"), ctx)
    for o in obs:
        o["rareza"], o["juego"], o["material"], o["peso"] = RARITY, SETNAME, "Tela", "Ligera"
        o["semilla"], o["variantes"] = c.get("seed", 0), SEEDS
    return obs


def fixed(ctx, tb, mats):
    """Gold wrist bands and the Custodia's boots with gold knee cops: one each, the same in every seed."""
    from taller import comunes, tela
    guantes = tela.munequeras(ctx)[0]
    guantes.name = PREFIX + "guantes_m"
    comunes.remapear(guantes, tb[0])
    botas = comunes.botas_rodillera(ctx)[0]            # already the Custodia's own ids
    botas.name = PREFIX + "botas_m"
    obs = [comunes.armar(guantes, ctx, mats=mats, juego=True), comunes.armar(botas, ctx, mats=mats, juego=True)]
    for o in obs:
        o["rareza"], o["juego"], o["material"], o["peso"] = RARITY, SETNAME, "Tela", "Ligera"
    return obs


def remove(obs):
    import bpy
    for o in obs:
        me = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.meshes.remove(me)


def main(args):
    import bpy
    import custodia_sanador as cs
    import custodia_sanador_m as cm
    from taller import contexto, entrega
    gate = "puerta" in args
    only = next((int(a[8:]) for a in args if a.startswith("semilla=")), None)
    hojas = not gate and "sin_hojas" not in args and only is None
    exportar = not gate and "sin_exportar" not in args and only is None
    os.makedirs(TILES, exist_ok=True)
    ctx = contexto.Ctx("m")
    tb = tables()
    base = cs.mats()
    entrega.luz()
    cm._paint_civil_trousers(ctx.body)
    wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
    ctx.body.hide_render = False        # open_sex hides the body: face, neck and hands must show
    fijas = fixed(ctx, tb, base)
    print("PIEZAS FIJAS", [o.name for o in fijas])
    seeds = [only] if only is not None else list(SHEET_SEEDS)
    for k, seed in enumerate(seeds):
        c = dict(variant(seed), seed=seed)
        print("SEMILLA", seed, label_es(seed, c))
        ctx.pieces = list(fijas)
        obs = compose(ctx, c, tb, seed_mats(base, c["accent"]))
        ctx.pieces = fijas + obs
        if gate:
            pose, rz, pv, oz = GATE_SIT
            entrega.toma(ctx, os.path.join(TILES, "g%d_sentada.png" % seed), rz, pv, oz, GATE_PX, pose=pose, altura=HEIGHT)
            pose, rz, pv, oz = GATE_B100
            entrega.toma(ctx, os.path.join(TILES, "g%d_b100.png" % seed), rz, pv, oz, GATE_PX, pose=pose, b=100, altura=HEIGHT)
            pose, rz, pv, oz = GATE_B100
            entrega.toma(ctx, os.path.join(TILES, "g%d_b0.png" % seed), rz, pv, oz, GATE_PX, pose=pose, altura=HEIGHT)
            entrega.toma(ctx, os.path.join(TILES, "g%d_b70.png" % seed), rz, pv, oz, GATE_PX, pose=pose, b=70, altura=HEIGHT)
            pose, rz, pv, oz = GATE_CHEST
            for bb in (0, 70, 100):
                entrega.toma(ctx, os.path.join(TILES, "g%d_pecho_b%d.png" % (seed, bb)), rz, pv, oz, GATE_PX, pose=pose, b=bb, altura=HEIGHT)
            if k == 0:
                pose, rz, pv, oz = GATE_FACE
                entrega.toma(ctx, os.path.join(TILES, "g_cara.png"), rz, pv, oz, GATE_PX, pose=pose, altura=HEIGHT)
        if hojas:
            for nm, rz in PAIR_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (seed, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
            if k == 0:
                for nm, pose, rz, pv, oz in MAIN_VIEWS:
                    entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, altura=HEIGHT)
                for nm, rz, pv, oz, _ in DETAIL_VIEWS:
                    entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, altura=HEIGHT)
        ctx.set_pose("abajo", 0)
        if not gate:
            path = KIT if (k == 0 and only is None) else os.path.join(OUT, "custodia_mt_s%d.blend" % seed)
            for h in wig or ():
                h.hide_render = True            # the saved kit has no sheet hair
            bpy.ops.wm.save_as_mainfile(filepath=path, copy=True)
            for h in wig or ():
                h.hide_render = False
            print("GUARDADO", path)
        if k < len(seeds) - 1:
            remove(obs)
        sys.stdout.flush()
    if exportar:
        for k, seed in enumerate(SHEET_SEEDS):
            src = KIT if k == 0 else os.path.join(OUT, "custodia_mt_s%d.blend" % seed)
            names = ["pecho", "piernas"] if k else ["pecho", "piernas", "guantes", "botas"]
            for n in names:
                entrega.exportar(src, PREFIX + n + "_m", "%s%s_s%d_m" % (PREFIX, n, k) if n in ("pecho", "piernas") else PREFIX + n + "_m", PREFIX, out=OUT)


def hojas_pillow(gate=False):
    from taller import entrega
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    if gate:
        rows = [[t("g%d_sentada" % s) for s in SHEET_SEEDS[:4]], [t("g%d_sentada" % s) for s in SHEET_SEEDS[4:]],
                [t("g%d_b100" % s) for s in SHEET_SEEDS[:4]], [t("g%d_b100" % s) for s in SHEET_SEEDS[4:]]]
        entrega.tablero(rows, os.path.join(TILES, "puerta.png"), GATE_PX, GATE_PX)
        return
    entrega.tablero([[t("frente"), t("34"), t("espalda"), t("perfil")], [t("34izq"), t("34atras"), t("p_guardia"), t("p_sentada")]],
                    os.path.join(SHEET_DIR, "custodia_mt.png"), SHEET_PX, SHEET_PX * 1650 // 1000)
    d = DETAIL_VIEWS
    entrega.tablero([[t(d[0][0]), t(d[1][0])], [t(d[2][0]), t(d[3][0])]], os.path.join(SHEET_DIR, "custodia_mt_detalle.png"), DETAIL_PX, DETAIL_PX,
                    etiquetas=[[d[0][4], d[1][4]], [d[2][4], d[3][4]]])
    pares, tex = [], []
    for seed in SHEET_SEEDS:
        pares.append((t("s%d_f" % seed), t("s%d_34" % seed)))
        tex.append(label_es(seed, variant(seed)))
    filas = [[p for pair in pares[r:r + 2] for p in pair] for r in range(0, 8, 2)]
    labs = [[x for pair in zip(tex[r:r + 2], [None, None]) for x in pair] for r in range(0, 8, 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "custodia_mt_semillas.png"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow(gate="puerta" in a)
    else:
        main(a)
