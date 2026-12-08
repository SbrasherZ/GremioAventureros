"""Common archer cloth set (Marksman), MAN: twelve looks like hers (s0..s7 elven, s8..s11 human), composed from the pieces library
(taller/) plus the archer's own limb pieces (arquera_comun.py) lifted to his height. Approach approved by the author on 2026-12-08
(sketch: elven and human bases, less fan service and sturdier than hers: trousers always, knee boots, a tunic to mid-thigh).

    blender -b --factory-startup --threads 2 --python arquero_comun_m.py -- [semilla=K] [sin_hojas] [sin_exportar]
        solo_exportar  only the FBX, from the saved .blend files
        semilla=K   build only look K (0..11) and save salida/Armaduras/arquero_m_s<K>.blend (sheet tiles too with con_hojas)
        default     the 12 looks: tiles, one .blend per look, FBX (pecho/piernas per look; brazales/botas elven and human)
    python arquero_comun_m.py hojas     (Pillow: the gallery sheets from the tiles)

Pieces: tela.corpino (closed round neck, cream piping), tela.falda_tunica (the Peregrino's A-line tunic skirt on its yoke, mid-thigh or
short, hip slits or closed; elven: leaf-pointed hem through peregrino_sanador.hem_wave and the vine embroidery on its hem band; human:
straight hem, darker linen guard band), close linen trousers on the same object, comunes.cinto, colgante "bolsa"; from arquera_comun:
sleeves (wraps / detached / none), the leaf-pointed capelet with fallen hood and clasp, the laced bracers and the knee boots.
Materials are the woman's (arquera_lino, lino2, lana, ribete, cordon, cuero, cuero2, hoja): Unity dyes them by the item seed.
"""
import contextlib
import math
import os
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)

OUT = os.path.join(HERE, "salida", "Armaduras")
TILES = os.path.join(OUT, "_tiles_arquero_m")
SHEET_DIR = os.path.join(HERE, "..", "..", "docs", "galeria", "personajes", "arquera_comun")
KIT = os.path.join(OUT, "arquero_m.blend")
PREFIX = "arquera_"
HEIGHT = 1.80                                          # m: his height (sheet pivots and ortho are fractions of it)
SHEET_PX, DETAIL_PX, PAIR_PX = 600, 1200, 480

# ------------------------------------------------------------------ the twelve looks (index = Unity's ArcherVariantOf(seed); palette = Unity's ArcherPaletteIndexOf)
KEYS = ("style", "sleeves", "capelet", "dress", "slits", "carry")
LOOKS = (
    ("elfica", "wraps", "on", "mid_thigh", "open", "pouch"),      # s0 base: the sketch
    ("elfica", "wraps", "off", "mid_thigh", "closed", "pouch"),
    ("elfica", "detached", "on", "short", "open", "none"),
    ("elfica", "none", "off", "short", "open", "pouch"),
    ("elfica", "wraps", "on", "short", "closed", "none"),
    ("elfica", "detached", "off", "mid_thigh", "open", "pouch"),
    ("elfica", "none", "on", "mid_thigh", "open", "none"),
    ("elfica", "wraps", "off", "short", "open", "pouch"),
    ("humana", "wraps", "on", "mid_thigh", "open", "pouch"),      # s8 human base
    ("humana", "wraps", "off", "short", "open", "none"),
    ("humana", "none", "on", "mid_thigh", "closed", "pouch"),
    ("humana", "detached", "off", "mid_thigh", "open", "pouch"),
)
N_ELVEN = 8
LABELS_ES = dict(style=dict(elfica="élfica", humana="humana"), sleeves=dict(wraps="mangas", detached="mangas sueltas", none="sin mangas"),
                 capelet=dict(on="esclavina", off="sin esclavina"), dress=dict(mid_thigh="medio muslo", short="corta"),
                 slits=dict(open="tajos", closed="cerrada"), carry=dict(pouch="bolsa", none="sin bolsa"))

LEAF_POINTS = 12            # leaf points round the elven tunic hem (hers: 10 on a narrower tunic)
LEAF_DEPTH = 0.040          # m: leaf tip below the valleys (hers TUNIC_POINT_D)
TROUSERS_TOP = 0.072        # m over the crotch: above the yoke's leg line (YOKE_OUT 0.042), hidden under the yoke
TROUSERS_LEG = -0.62        # m under the crotch: the trousers' hem, inside the boot shaft (cuero_ligero's man trousers)
TROUSERS_EASE = 0.0040      # m: under the yoke (2.6 mm) so the yoke covers the pelvis; the boot shaft (5.6 mm) goes over them
MAN_SIT = dict(outer_hang=True, outer_hang_w=0.13, outer_pull=0.5)     # seated: the skirt's sides hang down beside the thigh instead of spreading out as wings
SLEEVE_START_M = -0.020     # m past his UpperArm bone: starts under the bodice's shoulder (hers, +16 mm, left skin at his shoulder top without a capelet)
CAPE_SCALE = 1.06           # his capelet a little longer than hers (his height / hers)
CAPE_EASE_M = 0.016        # m: his capelet's ease (hers 0.011): at Muscle_High his sleeve tops showed through it (encima_de tore it: holes)
HOOD_SCALE = 1.12           # his fallen hood longer: on his wider back hers read as a flat ridge
HOOD_COWL_M = 0.040         # m: his hood's cowl bulge (hers HOOD_COWL_MAX 0.028)
AC0 = 30                    # face ids of the archer's 8 materials in the merged objects (the Peregrino's are 0..27)
NMAT = 40


def look(k):
    return dict(zip(KEYS, LOOKS[k % len(LOOKS)]), k=k % len(LOOKS))


def palette(k):
    return k % 4 + (4 if k >= N_ELVEN else 0)


def label_es(c):
    return "s%d: %s" % (c["k"], " / ".join(LABELS_ES[x][c[x]] for x in KEYS))


def leaf_wave(t):
    """Elven tunic hem: a sharp leaf tip at the centre front and every 2 pi / LEAF_POINTS (cj.tooth 'pico', as her tunic)."""
    import cuero_juegos as cj
    return -LEAF_DEPTH * float(cj.tooth(t * LEAF_POINTS / (2.0 * math.pi) + 0.5, "pico"))


def tables(human):
    """Peregrino ids -> archer ids (+AC0) and the library bench ids -> archer ids."""
    import arquera_comun as ac
    import peregrino_sanador as ps
    from taller.comunes import MAT
    a = lambda i: AC0 + i      # noqa: E731
    trim = a(ac.LINEN2) if human else a(ac.CORD)
    pst = {i: a(ac.LINEN) for i in range(28)}
    pst.update({ps.LINEN: trim, ps.SILVER_TRIM: trim, ps.SILVER: a(ac.HOJA), ps.LEA: a(ac.LEA), ps.LEA2: a(ac.LEA2), ps.EDGE: a(ac.LEA2)})
    for c in ps.COLOUR_NAMES:
        pst[ps.HEM_SLOTS[c]] = a(ac.LINEN2) if human else a(ac.RIBETE)
    bench = {MAT["cuero"]: a(ac.LEA), MAT["cuero2"]: a(ac.LEA2), MAT["oro"]: a(ac.HOJA), MAT["plata"]: a(ac.HOJA), MAT["tela"]: a(ac.LINEN),
             MAT["tela2"]: a(ac.LINEN), MAT["hilo"]: a(ac.CORD), MAT["hoja"]: a(ac.HOJA), MAT["papel"]: a(ac.CORD), MAT["vidrio"]: a(ac.HOJA)}
    return pst, bench


def materials(k):
    """The archer's 8 PBR materials in look k's palette at AC0..AC0+7 (the rest unused fillers)."""
    import arquera_comun as ac
    ac._MAT_CFG[0] = dict(pal=palette(k))
    m = ac.mats()
    return [m[0]] * AC0 + m + [m[0]] * (NMAT - AC0 - len(m))


@contextlib.contextmanager
def lifted(ctx):
    """arquera_comun's heights (hers) lifted to him: capelet and hood by his neck, boots between his foot and knee."""
    import arquera_comun as ac
    from taller import comunes, tela
    dn = tela._dz_neck(ctx)
    up, _ = comunes.leg_z(ctx)
    u = lambda z: float(up(z))      # noqa: E731
    with tela.parchear(ac, CAPE_TOP_Z=ac.CAPE_TOP_Z + dn, HOOD_TOP_Z=ac.HOOD_TOP_Z + dn, CLASP_Z=ac.CLASP_Z + dn,
                       CAPE_LOW_SKIN_Z=ac.CAPE_LOW_SKIN_Z + dn, CAPE_RAY_Z=tuple(z + dn for z in ac.CAPE_RAY_Z), CAPE_AX_Z=ac.CAPE_AX_Z + dn,
                       CAPE_DROP=tuple(d * CAPE_SCALE for d in ac.CAPE_DROP), HOOD_LEN=tuple(d * HOOD_SCALE for d in ac.HOOD_LEN),
                       HOOD_COWL_MAX=HOOD_COWL_M, CAPE_EASE=CAPE_EASE_M,
                       SLEEVE_START_X=SLEEVE_START_M, SLEEVE_START_X_V=SLEEVE_START_M,
                       BOOT_Z0=u(ac.BOOT_Z0), BOOT_Z1=u(ac.BOOT_Z1), BOOT_CUFF_Z0=u(ac.BOOT_CUFF_Z0), BOOT_CUFF_Z1=u(ac.BOOT_CUFF_Z1),
                       HUMAN_BOOT_CUFF_Z0=u(ac.HUMAN_BOOT_CUFF_Z0), BOOT_STRAPS=tuple((u(z), w) for z, w in ac.BOOT_STRAPS)):
        yield


def _car_piece(ctx, name, tag, mask, build, sub=None):
    """A Pieza out of an arquera_comun builder that fills a gr.Car: its ids moved to AC0+."""
    import arquera_comun as ac
    import guerrero_oso as gu
    from taller import comunes, tela
    ghost = gu.Ghost(ctx.skin)
    car = ac.gr.Car(ghost, mask) if mask is not None else ac.gr.Car(ghost)
    build(car)
    D = car.bind()
    D.part_tag = tag
    if sub:                 # vertices of faces of one material get their own part (the sleeve cords ride the sleeve: comunes.montar)
        mat, sub_tag = sub
        on = np.zeros(len(D.v), bool)
        for q, m, _, _ in D.f:
            if m == mat:
                on[list(q)] = True
        edges = np.flatnonzero(np.diff(np.concatenate([[0], on.astype(int), [0]])))
        D.part_ranges = [(int(a), int(b), sub_tag) for a, b in zip(edges[::2], edges[1::2])]
    pz = comunes.Pieza(name, [ghost], [D], keys=tela.llaves(ctx), mats=[None] * NMAT)      # mats set: unir must not remap it with the bench table
    comunes.remapear(pz, {i: AC0 + i for i in range(8)})
    return pz


def falda(ctx, c, pst):
    """The tunic skirt with its yoke and the trousers (one object, `piernas`)."""
    import arquera_comun as ac
    import banador_f as bf
    import cuero_juegos as cj
    import cuero_ligero as cl
    import peregrino_sanador as ps
    from taller import comunes, tela
    human = c["style"] == "humana"
    extra = dict(HEM_BAND_CANVAS=(ac.VINE_U, ps.HEM_BAND_CANVAS[1]))       # the vine canvas repeats every VINE_U along the hem band
    extra["hem_wave"] = (lambda t: 0.0) if human else leaf_wave        # human: a straight hem
    with tela.parchear(ps, **extra):
        pz = tela.falda_tunica(ctx, dress=c["dress"], slits=c["slits"] == "open")[0]
    old = pz.wrap

    @contextlib.contextmanager
    def wrap():
        with old(), tela.parchear(ps, **extra):
            yield
    pz.wrap = wrap
    pz.sit_over = pz.sit_over or MAN_SIT
    pz.decos = [D for D in pz.decos if getattr(D, "part_tag", None) != "front_band"]      # the Peregrino's silver-leaf band
    skin, C = ctx.skin, ctx.C
    tr = cj.layer(skin, C, cl.cut_shorts(C, dict(top=TROUSERS_TOP, in_=TROUSERS_LEG, out=TROUSERS_LEG)), TROUSERS_EASE,
                  bf.vnormals(skin.P0, skin.T), torso=True, split=False, trim=0, seams=(C.side,), mats=(AC0 + ac.LINEN2, AC0 + ac.LINEN2))
    tr.wall_mat = AC0 + ac.LINEN2
    pz.layers.insert(1, tr)
    pz.layer_tags.append((tr, "shorts"))
    comunes.remapear(pz, pst)
    pz.name = PREFIX + "piernas_m"
    return pz


def compose(ctx, c, mats):
    """Look c's chest and legs objects."""
    import arquera_comun as ac
    from taller import comunes, tela
    human = c["style"] == "humana"
    pst, bench = tables(human)
    cfg = dict(ac.BASE_CHEST, sleeves=c["sleeves"], capelet=c["capelet"], style=c["style"])
    ac._style(cfg)
    fz = falda(ctx, c, pst)
    corp = tela.corpino(ctx, rim=True, banda=False, brazos=c["sleeves"] != "wraps")[0]
    comunes.remapear(corp, pst)
    host = corp.layers[0]
    partes = [corp]
    skin, C = ctx.skin, ctx.C
    with lifted(ctx):
        if c["sleeves"] != "none":
            partes.append(_car_piece(ctx, "mangas", "sleeve", None, lambda car: ac.sleeves(car, skin, C, cfg), sub=(ac.CORD, "sleeve_band")))
            comunes.remapear(partes[-1], {AC0 + ac.LINEN2: AC0 + ac.LINEN})      # the tunic's own cloth: a darker sleeve read as an under-shirt (author 2026-12-08: that is the civil clothes' job)
        if c["capelet"] == "on":
            def cape(car):
                car.clear, car.rounds = 0.008, 10
                ac.cap_free_and_hood(car, skin, C, ctx.body, ctx.rig, host, [], [], cfg)
            partes.append(_car_piece(ctx, "esclavina", "cape", (skin.warm < 0.5) & (skin.wleg < 0.5), cape))
    cinto = comunes.cinto(ctx, sobre=[host, fz.layers[0]])
    partes.append(cinto)
    if c["carry"] == "pouch":
        partes.append(comunes.colgante(ctx, "bolsa", cinto, hm=fz.hm))
    pecho = comunes.unir(PREFIX + "pecho_m", partes, tabla=bench)
    with lifted(ctx):
        obs = [comunes.armar(pecho, ctx, mats=mats, juego=True), comunes.armar(fz, ctx, mats=mats, juego=True)]
    comunes.sobre_cuerpo(obs[0], ctx)
    if c["sleeves"] != "none":
        comunes.montar(obs[0], ("sleeve_band",), ("sleeve",), ctx)          # the cords keep their height over the grown sleeve
    if c["capelet"] == "on":
        comunes.montar(obs[0], ("cape",), ("bodice", "sleeve"), ctx)        # and the capelet over the grown sleeve tops
        comunes.sobre_cuerpo(obs[0], ctx, solo=("cape",))
    for o in obs:
        o["rareza"], o["juego"], o["material"], o["peso"] = ac.RARITY, ac.SETNAME, "Tela", "Ligera"
        o["semilla"], o["variantes"] = c["k"], len(LOOKS)
    return obs


def fixed(ctx, human, k):
    """Bracers and boots of one style (arquera_comun's own builders on his body): arquera_{brazales,botas}[_h]_m."""
    import arquera_comun as ac
    from taller import tela
    cfg = dict(ac.BASE, style="humana" if human else "elfica", pal=palette(k))
    keys = tela.llaves(ctx)
    obs = []
    with lifted(ctx):
        for slot, fn in (("arms", ac.arms), ("feet", ac.feet)):
            ob = fn(ctx.C, ctx.body, ctx.rig, ctx.skin, keys, cfg)
            ac.finalize_piece(slot, ob, ctx.rig, ctx.skin, ctx.C, ctx.body, cfg=cfg, sit=False)
            ob.name = "%s%s%s_m" % (PREFIX, ac.NAMES[slot], "_h" if human else "")
            obs.append(ob)
    return obs


def remove(obs):
    import bpy
    for o in obs:
        me = o.data
        bpy.data.objects.remove(o, do_unlink=True)
        bpy.data.meshes.remove(me)


MAIN_VIEWS = (("frente", "abajo", 0, 0.56, 1.22), ("34", "abajo", 30, 0.56, 1.22), ("espalda", "abajo", 180, 0.56, 1.22), ("perfil", "abajo", 90, 0.56, 1.22),
              ("p_paso", "paso", 30, 0.56, 1.22), ("p_guardia", "guardia", 30, 0.56, 1.22), ("p_sentada", "sentada", 35, 0.46, 1.05), ("p_b100", "abajo", 30, 0.56, 1.22))
PAIR_VIEWS = (("f", 0), ("34", 30))


def blend_of(k):
    return KIT if k == 0 else os.path.join(OUT, "arquero_m_s%d.blend" % k)


def main(args):
    import bpy
    import custodia_sanador_m as cm
    from taller import contexto, entrega
    only = next((int(a[8:]) for a in args if a.startswith("semilla=")), None)
    hojas = "sin_hojas" not in args and (only is None or "con_hojas" in args)
    exportar = ("sin_exportar" not in args and only is None) or "solo_exportar" in args
    os.makedirs(TILES, exist_ok=True)
    ctx = contexto.Ctx("m")
    entrega.luz()
    wig = None
    if hojas:
        wig = cm._attach_sheet_hair(ctx.body, ctx.rig)
        ctx.body.hide_render = False        # open_sex hides the body
    looks = [] if "solo_exportar" in args else [only] if only is not None else list(range(len(LOOKS)))     # solo_exportar: FBX from the saved .blend files (after a crash)
    fijas = {}
    for n, k in enumerate(looks):
        c = look(k)
        human = c["style"] == "humana"
        print("LOOK", label_es(c))
        if human not in fijas:
            for o in fijas.get(not human, []):
                o.hide_render = True
            fijas[human] = fixed(ctx, human, k)
        for o in fijas[human]:
            o.hide_render = False
        ctx.pieces = list(fijas[human])
        obs = compose(ctx, c, materials(k))
        ctx.pieces = fijas[human] + obs
        if hojas:
            for nm, rz in PAIR_VIEWS:
                entrega.toma(ctx, os.path.join(TILES, "s%d_%s.png" % (k, nm)), rz, 0.56, 1.22, PAIR_PX, altura=HEIGHT)
            if k in (0, N_ELVEN):
                tag = "" if k == 0 else "h_"
                for nm, pose, rz, pv, oz in MAIN_VIEWS:
                    entrega.toma(ctx, os.path.join(TILES, tag + nm + ".png"), rz, pv, oz, SHEET_PX, pose=pose, b=100 if nm == "p_b100" else 0, altura=HEIGHT)
        ctx.set_pose("abajo", 0)
        for h in wig or ():
            h.hide_render = True
        bpy.ops.wm.save_as_mainfile(filepath=blend_of(k), copy=True)
        for h in wig or ():
            h.hide_render = False
        print("GUARDADO", blend_of(k))
        if n < len(looks) - 1:
            remove(obs)
        sys.stdout.flush()
    if exportar:
        import arquera_comun as ac
        entrega.plain = ac._plain_mat_name          # palette materials (arquera_lino_p3) export under the plain name Unity tints
        for k in range(len(LOOKS)):
            for n in ("pecho", "piernas"):
                entrega.exportar(blend_of(k), PREFIX + n + "_m", "%s%s_s%d_m" % (PREFIX, n, k), PREFIX, out=OUT)
            if k in (0, N_ELVEN):
                h = "" if k == 0 else "_h"
                for n in ("brazales", "botas"):
                    entrega.exportar(blend_of(k), PREFIX + n + h + "_m", PREFIX + n + h + "_m", PREFIX, out=OUT)


def hojas_pillow():
    from taller import entrega
    t = lambda n: os.path.join(TILES, n + ".png")      # noqa: E731
    for tag, name in (("", "arquero_m.png"), ("h_", "arquero_humano_m.png")):
        v = [tag + x[0] for x in MAIN_VIEWS]
        entrega.tablero([[t(x) for x in v[:4]], [t(x) for x in v[4:]]], os.path.join(SHEET_DIR, name), SHEET_PX, SHEET_PX * 1650 // 1000)
    for lo, hi, name in ((0, N_ELVEN, "arquero_semillas_m.png"), (N_ELVEN, len(LOOKS), "arquero_humano_semillas_m.png")):
        ks = list(range(lo, hi))
        filas = [[t("s%d_%s" % (k, v)) for k in ks[r:r + 2] for v in ("f", "34")] for r in range(0, len(ks), 2)]
        labs = [[x for k in ks[r:r + 2] for x in (label_es(look(k)), None)] for r in range(0, len(ks), 2)]
        entrega.tablero(filas, os.path.join(SHEET_DIR, name), PAIR_PX, PAIR_PX * 1100 // 1000, etiquetas=labs)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else sys.argv[1:]
    if "hojas" in a:
        hojas_pillow()
    else:
        main(a)
