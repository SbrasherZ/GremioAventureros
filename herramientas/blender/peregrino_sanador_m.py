"""Uncommon cloth set "del Peregrino" (Healer), MAN: the first set composed only from the pieces library (taller/, TALLER.md 7f).

    blender -b --factory-startup --threads 2 --python peregrino_sanador_m.py -- [semilla=N] [sin_hojas] [sin_exportar] [detalle]
        semilla=N   build only seed N (any of 0..SEEDS-1) and save salida/Armaduras/peregrino_m_s<N>.blend: what the bench measures
        default     the 8 sheet seeds: tiles, the three gallery sheets' tiles, kit .blend, FBX (pecho/piernas per seed, guantes/botas once)
Pieces: tela.corpino (shared host: neck piping, silver-leaf front band), estola, muceta, manga, falda_tunica (long / ankle, hip slits),
comunes.cinto (over the bodice and yoke), colgante, cordon, tela.munequeras, comunes.botas_rodillera (silver). Nothing else.
Outputs: salida/Armaduras/peregrino_m.blend, peregrino_{pecho,piernas}_s<k>_m.fbx, peregrino_{guantes,botas}_m.fbx (copied to the game), tiles in
salida/Armaduras/_tiles_peregrino_m; the sheets are put together by `python peregrino_sanador_m.py hojas` (Pillow, no Blender).
"""
import itertools
import math
import os
import sys

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_peregrino_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "sanador_peregrino")
KIT = os.path.join(OUT, "peregrino_m.blend")
PREFIX, RARITY, SETNAME = "peregrino_", "PocoComun", "del Peregrino"
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 1200, 520          # tile sizes of the three sheets
HEIGHT = 1.80                                          # m: his height (the woman's tables use 1.70: pivots and ortho are fractions)

# ------------------------------------------------------------------ seeds: the axes of the man's set (more than hers: 768 against 584)
DRESSES = ("long", "ankle")                            # mid-calf / ankle: a habit, never a skirt (her mid_thigh and short are left out)
SLITS = ("open", "closed")                             # side slits for walking, or the closed habit
MANTLES = ("mozzetta", "none")
SLEEVES = ("detached", "bell", "none")                 # none = silver armlets
STOLES = ("hanging", "none")
CARRIES = ("pouch_scroll", "censer", "book", "book_censer")      # his extra: the book and the censer together
COLOURS = ("sky", "deep_blue", "wine", "teal")         # the Peregrino's dyed cloths: a seed changes colour, never material
COMBOS = list(itertools.product(DRESSES, SLITS, MANTLES, SLEEVES, STOLES, CARRIES, COLOURS))
SEEDS = len(COMBOS)
HANGINGS = dict(pouch_scroll=("bolsa", "estuche"), censer=("incensario",), book=("libro",), book_censer=("libro", "incensario"))
LABELS_ES = dict(dress=dict(long="hábito largo", ankle="hábito al tobillo"), slits=dict(open="con tajos", closed="cerrado"),
                 mantle=dict(mozzetta="muceta", none="sin muceta"), sleeves=dict(detached="mangas sueltas", bell="campana", none="brazaletes"),
                 stole=dict(hanging="estola", none="sin estola"),
                 carry=dict(pouch_scroll="bolsa y estuche", censer="incensario", book="devocionario", book_censer="libro e incensario"),
                 colour=dict(sky="celeste", deep_blue="azul profundo", wine="vino", teal="cerceta"))
SHEET_TARGETS = (("long", "open", "mozzetta", "detached", "hanging", "pouch_scroll", "sky"),
                 ("ankle", "open", "mozzetta", "bell", "hanging", "censer", "deep_blue"),
                 ("long", "closed", "none", "detached", "hanging", "book", "wine"),
                 ("ankle", "open", "mozzetta", "none", "none", "book_censer", "teal"),
                 ("long", "open", "none", "bell", "hanging", "pouch_scroll", "wine"),
                 ("ankle", "closed", "mozzetta", "detached", "none", "censer", "sky"),
                 ("long", "open", "mozzetta", "bell", "none", "book", "deep_blue"),
                 ("ankle", "open", "none", "detached", "hanging", "book_censer", "teal"))
SHEET_SEEDS = tuple(COMBOS.index(t) for t in SHEET_TARGETS)
assert SHEET_SEEDS[0] == 0 and len(set(SHEET_SEEDS)) == 8


def variant(seed):
    return dict(zip(("dress", "slits", "mantle", "sleeves", "stole", "carry", "colour"), COMBOS[seed % SEEDS]))


def label_es(seed, c):
    return "s%d: %s / %s / %s / %s / %s / %s / %s" % (seed, *(LABELS_ES[k][c[k]] for k in ("dress", "slits", "mantle", "sleeves", "stole", "carry", "colour")))


# ------------------------------------------------------------------ the sheets' views (name, pose, yaw, pivot, ortho): fractions of his height
MAIN_VIEWS = (("frente", "abajo", 0, 0.56, 1.22), ("34", "abajo", 30, 0.56, 1.22), ("espalda", "abajo", 180, 0.56, 1.22), ("perfil", "abajo", 90, 0.56, 1.22),
              ("34izq", "abajo", -35, 0.56, 1.22), ("34atras", "abajo", 145, 0.56, 1.22), ("p_guardia", "guardia", 30, 0.56, 1.22),
              ("p_sentada", "sentada", 35, 0.46, 1.05))
DETAIL_VIEWS = (("det_muceta", 15, 0.755, 0.25, "muceta, botones y estola"), ("det_espalda", 165, 0.690, 0.26, "espalda y emblema de las Siete Lámparas"),
                ("det_cintura", -40, 0.560, 0.28, "cinto, cordón, bolsa y estuche"), ("det_botas", 24, 0.250, 0.36, "ribete de plata, tajo y botas"))
PAIR_VIEWS = (("f", 0), ("34", 30))                    # front and 3/4 of each seed (pivot / ortho of the main views)


def build_tables():
    """Material ids of the library's bench pieces (cinto, colgantes, cordon) and of the Custodia's boots -> the Peregrino's (silver in place of gold)."""
    import custodia_sanador as cs
    import peregrino_sanador as ps
    from taller.comunes import MAT
    bench = {MAT["cuero"]: ps.LEA, MAT["oro"]: ps.SILVER, MAT["plata"]: ps.SILVER, MAT["cuero2"]: ps.LEA2, MAT["tela"]: ps.LINEN, MAT["papel"]: ps.PAPER,
             MAT["hoja"]: ps.LEAF, MAT["vidrio"]: ps.GLASS, MAT["tela2"]: ps.DYED_SLOTS["sky"], MAT["hilo"]: ps.SILVER_TRIM}
    boots = {cs.LEA: ps.LEA, cs.EDGE: ps.EDGE, cs.GOLD: ps.SILVER, cs.GOLD_TRIM: ps.SILVER_TRIM, cs.LEA2: ps.LEA2, cs.BRASS: ps.SILVER,
             cs.GLASS: ps.GLASS, cs.BOOK_LEA: ps.BOOK_LEA, cs.PAPER: ps.PAPER, cs.LINEN: ps.LINEN}
    return bench, boots


def seed_mats(base, colour):
    """The slots of the base look (colour sky) with the seed's dyed cloth, its facing and its hem in the places of the sky ones."""
    import peregrino_sanador as ps
    m = list(base)
    for slots in (ps.DYED_SLOTS, ps.FACING_SLOTS, ps.HEM_SLOTS):
        m[slots["sky"]] = base[slots[colour]]
    return m


PECHO_MEAS = {"PEN_N": 1900, "ESTIRA_P95": 68.0, "CERCA_N": 8, "BORDE_P95_MM@stole": 21.0}     # the man's first set, measured on its 8 seeds in 6 poses (seated 1563 with the book and censer on the thigh; chest b100 57.2 deg; 7 islands; stole 18.0 at guardia b100) +20 %


def compose(ctx, c, tabla, mats):
    """The seed's chest and legs: library pieces only. Returns [chest_object, legs_object]."""
    from taller import comunes, tela
    falda = tela.falda_tunica(ctx, dress=c["dress"], slits=c["slits"] == "open")[0]
    falda.name = PREFIX + "piernas_m"
    corp = tela.corpino(ctx, brazos=c["sleeves"] != "bell")[0]
    host = corp.layers[0]
    cinto = comunes.cinto(ctx, sobre=[host, falda.layers[0]])
    partes = [corp]
    if c["stole"] == "hanging":
        partes.append(tela.estola(ctx, host)[0])
    if c["mantle"] == "mozzetta":
        partes.append(tela.muceta(ctx, host)[0])
    partes += [tela.manga(ctx, c["sleeves"])[0], cinto]
    partes += [comunes.colgante(ctx, k, cinto, hm=falda.hm) for k in HANGINGS[c["carry"]]]
    partes.append(comunes.cordon(ctx, cinto, falda))
    pecho = comunes.unir(PREFIX + "pecho_m", partes, tabla=tabla)
    pecho.meas.update({k: (v, None) for k, v in PECHO_MEAS.items()})
    obs = [comunes.armar(pecho, ctx, mats=mats, juego=True), comunes.armar(falda, ctx, mats=mats, juego=True)]
    comunes.sobre_cuerpo(obs[0], ctx)        # the man's heavy keys: the shoulders and sleeve tops come back out of the skin
    for o in obs:
        o["rareza"], o["juego"], o["material"], o["peso"] = RARITY, SETNAME, "Tela", "Ligera"
        o["semilla"], o["variantes"] = c.get("seed", 0), SEEDS
    return obs


def fixed(ctx, tabla_botas, mats):
    """Wrist bands and boots: one each, the same in every seed."""
    from taller import comunes, tela
    guantes = tela.munequeras(ctx)[0]
    guantes.name = PREFIX + "guantes_m"
    botas = comunes.botas_rodillera(ctx)[0]
    botas.name = PREFIX + "botas_m"
    comunes.remapear(botas, tabla_botas)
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
    import custodia_sanador_m as cm
    import peregrino_sanador as ps
    from taller import contexto, entrega
    only = next((int(a[8:]) for a in args if a.startswith("semilla=")), None)
    hojas, exportar = "sin_hojas" not in args and (only is None or "con_hojas" in args), "sin_exportar" not in args and only is None
    os.makedirs(TILES, exist_ok=True)
    ctx = contexto.Ctx("m")
    tabla, tabla_botas = build_tables()
    base = ps.mats()
    entrega.luz()
    wig = None
    if hojas or "detalle" in args:
        cm._paint_civil_trousers(ctx.body)
        wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
        ctx.body.hide_render = False        # open_sex hides the body (the skin, face and hands show in the sheets; the civil trousers are painted on it)
    fijas = fixed(ctx, tabla_botas, seed_mats(base, "sky"))
    print("PIEZAS FIJAS", [o.name for o in fijas])
    seeds = [only] if only is not None else list(SHEET_SEEDS)
    for k, seed in enumerate(seeds):
        c = dict(variant(seed), seed=seed)
        print("SEMILLA", seed, label_es(seed, c))
        ctx.pieces = list(fijas)          # the last seed's pieces are gone
        obs = compose(ctx, c, tabla, seed_mats(base, c["colour"]))
        ctx.pieces = fijas + obs
        if hojas:
            for nm, rz in PAIR_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (seed, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
        if k == 0 and (hojas or "detalle" in args):
            for nm, pose, rz, pv, oz in MAIN_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, altura=HEIGHT)
            for nm, rz, pv, oz, _ in DETAIL_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, nm + ".png"), rz, pv, oz, DETAIL_PX, altura=HEIGHT)
        ctx.set_pose("abajo", 0)
        path = KIT if (k == 0 and only is None) else os.path.join(OUT, "peregrino_m_s%d.blend" % seed)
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
            src = KIT if k == 0 else os.path.join(OUT, "peregrino_m_s%d.blend" % seed)
            names = ["pecho", "piernas"] if k else ["pecho", "piernas", "guantes", "botas"]
            for n in names:
                entrega.exportar(src, PREFIX + n + "_m", "%s%s_s%d_m" % (PREFIX, n, k) if n in ("pecho", "piernas") else PREFIX + n + "_m", PREFIX, out=OUT)


def hojas_pillow():
    from taller import entrega
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    entrega.tablero([[t("frente"), t("34"), t("espalda"), t("perfil")], [t("34izq"), t("34atras"), t("p_guardia"), t("p_sentada")]],
                    os.path.join(SHEET_DIR, "peregrino_m.png"), SHEET_PX, SHEET_PX * 1650 // 1000)
    d = DETAIL_VIEWS
    entrega.tablero([[t(d[0][0]), t(d[1][0])], [t(d[2][0]), t(d[3][0])]], os.path.join(SHEET_DIR, "peregrino_m_detalle.png"), DETAIL_PX, DETAIL_PX,
                    etiquetas=[[d[0][4], d[1][4]], [d[2][4], d[3][4]]])
    pares, tex = [], []
    for seed in SHEET_SEEDS:
        pares.append((t("s%d_f" % seed), t("s%d_34" % seed)))
        tex.append(label_es(seed, variant(seed)))
    filas = [[p for pair in pares[r:r + 2] for p in pair] for r in range(0, 8, 2)]
    labs = [[x for pair in zip(tex[r:r + 2], [None, None]) for x in pair] for r in range(0, 8, 2)]
    entrega.tablero(filas, os.path.join(SHEET_DIR, "peregrino_m_semillas.png"), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
