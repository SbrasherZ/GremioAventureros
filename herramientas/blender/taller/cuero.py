"""Leather pieces of the workshop (TALLER.md 1, Cuero). Each is a function fn(ctx) -> [Pieza] that WRAPS the approved set code instead of
copying it: the set function builds the leather, this module picks which of its layers and decos make one piece, names their parts, adds
the seated key and declares the limits the bench holds them to. Sources: `cuero_ligero` (the Common sets, woman and man) and
`guerrero_oso` (the Warrior «del Oso Gris», approved 2026-11-30).

    jubon                corset | halter | vest of cuero_ligero with its OWN leather cups (no bra in view): jubon (seed 0, strapless corset),
                         jubon_corse (3), jubon_top (6, halter), jubon_chaleco (23, vest); the man's jerkin is his seed 0 vest
    peto_cuero_oso       the Oso's leather cuirass: three lames up the chest and two round the waist, with their trims and claw marks
                         (the mail under it and the iron plates over it are other pieces, not leather)
    brazales_cuero       cuero_ligero's glove-bracers: the glove, the cuff of the second leather, the straps and studs
    hombrera_cuero       cuero_ligero's shoulder cap of the second leather with its studs (the Oso's pauldron is steel and fur: not leather)
    faldon_tiras         the Oso's strip skirt: wool shorts, belt with the paw medallion, three rows of hanging panels and strips and the
                         two iron tassets; keys Sit_L/R of the lames (sentada.sit_lames, attribute `tira`)
    short_cuero          cuero_ligero's shorts: belt, pouches, thigh straps (the man's trousers are his seed 0)
    botas_cuero          cuero_ligero's boots: short (seed 0), high (5), knee (1); the man's are his seed 0
    PIEZAS / FAMILIAS    registry the bench reads (taller_prueba.py pieza=<name|cuero>); SOLO_MUJER the pieces without a man

Leather is skin copied and eased out (`cl.Layer`): every vertex is a fixed mix of skin vertices, so it follows every body key and the rigid
skinning is the body's own. The belts and straps of the sources are inside their pieces (no separate `cinto_cuero`: `comunes.cinto` is the
library's waist belt on the skin). The set code reads a woman's heights only where TALLER says; the Oso's are lifted for the man by
`ajuste_oso` (STRIPS, the hanging map's bottom), exactly 0 for her.
"""
import contextlib
import os
import sys

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import guerrero_oso as go  # noqa: E402
from taller import comunes, sentada, tela  # noqa: E402
from taller.comunes import Pieza  # noqa: E402

# ---------------------------------------------------------------- the seeds the pieces are taken from (cl.variant(seed): Comun, the woman)
SEED_JUBON = 0          # palabra: strapless corset, `partida` cups (the approved kit cuero_ligero_f_s0)
SEED_CORSE = 3          # corse: corset with straps, `redonda` cups
SEED_TOP = 6            # top: halter, `partida` cups
SEED_CHALECO = 23       # chaleco: vest, `redonda` cups
SEED_BRAZALES = 0       # gloves s0 0.05, whole fingers
SEED_SHORT = 0          # short
SEED_BOTAS = 0          # cortas (low)
SEED_BOTAS_ALTAS = 5
SEED_BOTAS_RODILLA = 1
SEED_HOMBRERA = 1       # the chest it is cut out of (corse); the cap itself is SPAULDER
# the shoulder cap of cl.variant: r 0.062-0.074, drop 0.012-0.028, ease 0.008, side 0 both / 1 / -1, studs 0-2: the middle of those ranges
SPAULDER = dict(r=0.068, drop=0.020, ease=0.008, side=0, studs=1)

# ---------------------------------------------------------------- bench materials (flat colours; the sets' tables, names as the sources')
CUERO_MAT_NAMES = ("cuero", "ribete", "metal", "cuero2", "panuelo")
CUERO_MAT_RGB = ((0.36, 0.21, 0.11), (0.15, 0.09, 0.05), (0.46, 0.46, 0.49), (0.50, 0.32, 0.18), (0.20, 0.30, 0.24))
OSO_MAT_NAMES = ("cuero", "ribete", "acero", "cuero2", "malla", "pielbase", "pelo", "oscuro", "lana", "borde")     # go.LEATHER .. go.EDGE
OSO_MAT_RGB = ((0.30, 0.19, 0.11), (0.15, 0.09, 0.05), (0.55, 0.57, 0.62), (0.45, 0.30, 0.17), (0.35, 0.35, 0.38), (0.35, 0.30, 0.25),
               (0.55, 0.50, 0.43), (0.12, 0.12, 0.14), (0.12, 0.20, 0.32), (0.50, 0.50, 0.52))


def _mats(prefix, names, rgb):
    out = []
    for n, c in zip(names, rgb):
        m = bpy.data.materials.get(prefix + n) or bpy.data.materials.new(prefix + n)
        m.diffuse_color = c + (1.0,)
        out.append(m)
    return out


def cuero_mats():
    return _mats("cuero_", CUERO_MAT_NAMES, CUERO_MAT_RGB)


def oso_mats():
    return _mats("oso_", OSO_MAT_NAMES, OSO_MAT_RGB)


# ---------------------------------------------------------------- the source's build, captured instead of assembled

@contextlib.contextmanager
def capturando(mod, name):
    """The set's slot function ends in assemble (cuero_ligero) or piece (guerrero_oso): hold that call and keep (layers, decos)."""
    got = {}
    keep = getattr(mod, name), getattr(cl, "mats_for")
    if mod is cl:
        cl.assemble = lambda nm, body, rig, skin, layers, decos, mats, keys=True: got.update(layers=layers, decos=decos)
        cl.mats_for = lambda *a, **k: []
    else:
        setattr(mod, name, lambda slot, body, rig, skin, layers, decos, keys: got.update(layers=layers, decos=decos))
    try:
        yield got
    finally:
        setattr(mod, name, keep[0])
        cl.mats_for = keep[1]


def _lleva(ctx, fn, *args, mod=cl, hold="assemble"):
    with capturando(mod, hold) as got:
        fn(*args)
    return got["layers"], got["decos"]


def _spec(ctx, seed):
    """The woman's variant of that seed, or the man's own set (cuero_ligero has one seed for him)."""
    return cl.variant(seed) if ctx.fem else cl.SEEDS["m"][0]


def _tag(layers_tags, decos_tags):
    for D, t in decos_tags:
        D.part_tag = t
    return list(layers_tags)


def _meas(ctx, woman, man=None):
    return tela._meas(ctx, woman, man or {})


def _pieza(ctx, name, layers, decos, lt, dt, meas, ofrece=None, needs=(), post=(), mats=None, wrap=None):
    return [Pieza(name, layers, decos, keys=tela.llaves(ctx), meas=meas, mats=mats or cuero_mats(), layer_tags=_tag(lt, dt), fam="cuero",
                  ofrece=ofrece, needs=needs, post=post, wrap=wrap)]


# ---------------------------------------------------------------- Jubon

def jubon(ctx, seed=SEED_JUBON, name="jubon", meas=None):
    """The leather chest of cuero_ligero (`chest_parts`): corset, halter or vest cut from the skin, the panel seams, the two leather cups
    (cut with the cups whatever the cut does there: no breast skin by mistake), front straps, belts, studs, and the cowl or the shoulder
    caps when the seed has them. The man's is his jerkin (vest, straps, no cups)."""
    spec = _spec(ctx, seed)["chest"]
    layers, decos = cl.chest_parts(ctx.C, ctx.skin, spec)
    lt = [(layers[0], "jerkin")] + [(L, "cowl" if i == 1 and spec.get("cowl") else "spaulder") for i, L in enumerate(layers[1:], 1)]
    dt = [(decos[0], "jerkin_deco")] + [(D, "spaulder_deco") for D in decos[1:]]
    S = spec["cut"][1]
    m = _meas(ctx, MEAS_JUBON.get(name, MEAS_JUBON["jubon"]), MEAS_JUBON_M) if meas is None else dict(meas)
    if ctx.fem:
        m["COPAS"] = 0                  # her leather has its own cups: no breast skin without leather over it, on every bust bar
    return _pieza(ctx, name, layers, decos, lt, dt, m, ofrece={"cinto_abajo": float(ctx.C.z(S["bot"]))})


def hombrera_cuero(ctx):
    """The shoulder cap of the second leather (`cut_spaulder`, `chest_parts`' `spaulder`) both sides, with its studs along the crest. The
    rest of the chest the source builds with it is dropped."""
    spec = dict(_spec(ctx, SEED_HOMBRERA)["chest"], spaulder=dict(SPAULDER))
    layers, decos = cl.chest_parts(ctx.C, ctx.skin, spec)
    L, D = layers[-1], decos[-1]
    return _pieza(ctx, "hombrera_cuero", [L], [D], [(L, "spaulder")], [(D, "spaulder_deco")], _meas(ctx, MEAS_HOMBRERA, MEAS_HOMBRERA_M),
                  ofrece={"hombro": tuple(float(x) for x in ctx.C.B["UpperArm"])})


# ---------------------------------------------------------------- Brazales

def brazales_cuero(ctx):
    """cuero_ligero's glove-bracers (`bracers`): the glove from s0 of the forearm over the hand, the cuff of the second leather over the
    elbow end, buckled straps and studs. The woman's (seed 0) has whole fingers; the man's has his own."""
    spec = _spec(ctx, SEED_BRAZALES)
    layers, decos = _lleva(ctx, cl.bracers, ctx.C, ctx.body, ctx.rig, ctx.skin, spec["arms"], spec["tone"], True)
    return _pieza(ctx, "brazales_cuero", layers, decos, [(layers[0], "glove"), (layers[1], "glove_cuff")], [(decos[0], "glove_deco")],
                  _meas(ctx, MEAS_BRAZALES, MEAS_BRAZALES_M), ofrece={"codo": float(ctx.C.B["LowerArm"][2])})


# ---------------------------------------------------------------- Short

def short_cuero(ctx):
    """cuero_ligero's shorts (`legs`): the cut with its waist belt and buckle, hip pouches and thigh straps (the man's: his trousers). Leather
    skinned as the skin, so it needs no Sit key: only the loose flaps of the `calzon_faldon` look would (not this one)."""
    spec = _spec(ctx, SEED_SHORT)
    layers, decos = _lleva(ctx, cl.legs, ctx.C, ctx.body, ctx.rig, ctx.skin, spec["legs"], spec["tone"], True)
    lt = [(layers[0], "shorts")] + [(L, "flap") for L in layers[1:]]
    dt = [(decos[0], "shorts_belt")] + [(D, "flap_deco") for D in decos[1:]]
    return _pieza(ctx, "short_cuero", layers, decos, lt, dt, _meas(ctx, MEAS_SHORT, MEAS_SHORT_M),
                  ofrece={"cinto_arriba": float(ctx.C.M["crotch"] + spec["legs"]["belt"]["h"])})


# ---------------------------------------------------------------- Botas

def botas_cuero(ctx, seed=SEED_BOTAS, name="botas_cuero", meas=None):
    """cuero_ligero's boots (`boots_parts`): the shaft cut from the leg with its welt, sole and heel blocks, the folded cuff when the seed
    has one, and the buckled straps. Heights are in metres from the floor and belong to each set's body (the man has his own)."""
    spec = _spec(ctx, seed)["feet"]
    layers, decos = cl.boots_parts(ctx.C, ctx.skin, spec)
    lt = [(layers[0], "shaft")] + [(L, "shaft_cuff") for L in layers[1:]]
    return _pieza(ctx, name, layers, decos, lt, [(decos[0], "shaft_deco")], _meas(ctx, MEAS_BOTAS.get(name, MEAS_BOTAS["botas_cuero"]), MEAS_BOTAS_M),
                  ofrece={"rodilla": float(ctx.C.B["LowerLeg"][2])})


# ---------------------------------------------------------------- the Oso (woman: heights lifted for the man by ajuste_oso)

@contextlib.contextmanager
def ajuste_oso(ctx):
    """For the man the Oso's absolute heights go up by his crotch's difference for the length of a build: the strips' ends (`go.STRIPS`)
    and the bottom of the hanging map. For the woman: nothing is touched (dz is exactly 0)."""
    if ctx.fem:
        yield
        return
    dz = ctx.dz
    hm = cj.hang_map
    strips = dict(go.STRIPS, hem=tuple(h + dz for h in go.STRIPS["hem"]), under=tuple(h + dz for h in go.STRIPS["under"]), wool=go.STRIPS["wool"] + dz)
    with tela.parchear(go, STRIPS=strips), tela.parchear(cj, hang_map=lambda C, skin, top, bottom, under, *a, **k: hm(C, skin, top, bottom + dz, under, *a, **k)):
        yield


def peto_cuero_oso(ctx):
    """The Oso's leather cuirass (`go.chest`): three lames up the chest (the top one a yoke over the shoulders), the two round the waist
    tied behind with cords, their bound edges, stitches and claw marks. The source's mail shirt, wool cuffs and iron plates are dropped
    (not leather); worn over the mail they cover. The bands follow the bust through the evened master `Supple`."""
    with ajuste_oso(ctx):
        layers, decos = _lleva(ctx, go.chest, ctx.C, ctx.body, ctx.rig, ctx.skin, True, mod=go, hold="piece")
    n = len(go.BANDS) + len(go.LAMES)
    ls = layers[:n]
    ds = [D for D in decos if any(D.L is L for L in ls)]
    lt = [(L, "oso_band" if i < len(go.BANDS) else "oso_lame") for i, L in enumerate(ls)]
    dt = [(D, "oso_band_deco" if any(D.L is L for L in ls[:len(go.BANDS)]) else "oso_lame_deco") for D in ds]
    return _pieza(ctx, "peto_cuero_oso", ls, ds, lt, dt, _meas(ctx, MEAS_PETO_OSO, MEAS_PETO_OSO_M), mats=oso_mats(),
                  wrap=lambda: ajuste_oso(ctx), ofrece={"cinto_abajo": float(ctx.C.z(go.LAMES[0][0]))})


def _tira(ob, ctx, pz):
    """The source's `tira` attribute (go.piece: strip angle, row + 1, drop from the belt) that Sit_L/R reads, then the key (`sit_lames` -> `go.sit_keys`)."""
    tag = np.zeros((pz.n_all, 3))
    for D in pz.decos:
        if D.v and hasattr(D, "tag"):
            s = pz.at[id(D)]
            tag[s:s + len(D.v), 0], tag[s:s + len(D.v), 1] = D.tag
            tag[s:s + len(D.v), 2] = getattr(D, "top", D.V[:, 2].max()) - D.V[:, 2]
    ob.data.attributes.new("tira", "FLOAT_VECTOR", "POINT").data.foreach_set("vector", tag[pz.used].ravel())
    with contextlib.nullcontext() if ctx.fem else tela.parchear(fl, pose_sit=ctx.poses["sentada"]):       # the source seats her; the man sits as the bench does
        sentada.sit_lames(ob, ctx.body, ctx.rig, ctx.skin)
    ob.data.attributes.remove(ob.data.attributes["tira"])


def faldon_tiras(ctx):
    """The Oso's skirt of leather strips (`go.legs`): wool shorts, the wide belt with its paw medallion and studs, three rows of hanging
    pieces (wool panels, dark strips under, tan strips over the gaps) skinned as `libre` cloth with the thigh's share per strip, and the two iron
    tassets over the hips. Keys Sit_L/R lay the strips on the lap."""
    with ajuste_oso(ctx):
        layers, decos = _lleva(ctx, go.legs, ctx.C, ctx.body, ctx.rig, ctx.skin, True, mod=go, hold="piece")
    sh, bl = layers
    D, De, *hang = decos
    dt = [(D, "oso_belt_deco"), (De, "oso_belt_deco")] + [(f, "oso_tasset" if hasattr(f, "top") else "oso_strip") for f in hang]
    return _pieza(ctx, "faldon_tiras", layers, decos, [(sh, "oso_wool"), (bl, "oso_belt")], dt, _meas(ctx, MEAS_FALDON, MEAS_FALDON_M), mats=oso_mats(),
                  post=[_tira], wrap=lambda: ajuste_oso(ctx), ofrece={"cinto_abajo": float(ctx.C.M["crotch"] + 0.062)})


# ---------------------------------------------------------------- limits the pieces declare (calibrated: see TALLER.md 7e)
# Each piece is held to what its own build measures (max over abajo, paso, sentada, guardia, b100) + 20 %: the library keeps the source's full
# mesh. The comment is the measured value: PEN count/mm (25.0 = the bench's cap on arms in the armpit; the seated skirt's wool shorts 28.9), GAP max/p90,
# ESTIRA p90 %/p95 deg, CERCA. The man's dicts are the whole limit set of his build (the family's defaults are far looser).
MEAS_JUBON = {
    "jubon": {'PEN_N': 1701, 'PEN_MM': 25.0, 'GAP_MAX_MM': 38, 'GAP_P90_MM': 22.8, 'ESTIRA_P90': 261, 'ESTIRA_P95': 36.6, 'CERCA_N': 0},  # measured f: PEN 1417/25.0 GAP max 31.6 p90 19.0 ESTIRA 217.5/30.5 CERCA 0
    "jubon_corse": {'PEN_N': 1769, 'PEN_MM': 25.0, 'GAP_MAX_MM': 39, 'GAP_P90_MM': 23.6, 'ESTIRA_P90': 245, 'ESTIRA_P95': 36.8, 'CERCA_N': 0},  # measured f: PEN 1474/25.0 GAP max 31.7 p90 19.6 ESTIRA 203.8/30.6 CERCA 0
    "jubon_top": {'PEN_N': 1880, 'PEN_MM': 25.0, 'GAP_MAX_MM': 39, 'GAP_P90_MM': 13.2, 'ESTIRA_P90': 260, 'ESTIRA_P95': 28.7, 'CERCA_N': 0},  # measured f: PEN 1566/25.0 GAP max 31.7 p90 11.0 ESTIRA 216.2/23.9 CERCA 0
    "jubon_chaleco": {'PEN_N': 1132, 'PEN_MM': 25.0, 'GAP_MAX_MM': 39, 'GAP_P90_MM': 24.0, 'ESTIRA_P90': 255, 'ESTIRA_P95': 43.1, 'CERCA_N': 0},  # measured f: PEN 943/25.0 GAP max 31.8 p90 20.0 ESTIRA 212.1/35.9 CERCA 0
}
MEAS_JUBON_M = {'PEN_N': 563, 'PEN_MM': 25.0, 'GAP_MAX_MM': 26, 'GAP_P90_MM': 13.4, 'ESTIRA_P90': 51, 'ESTIRA_P95': 19.6, 'CERCA_N': 0}  # measured m: PEN 469/25.0 GAP max 21.2 p90 11.1 ESTIRA 42.5/16.3 CERCA 0
MEAS_HOMBRERA = {'PEN_N': 98, 'PEN_MM': 15.0, 'GAP_MAX_MM': 10, 'GAP_P90_MM': 9.6, 'CERCA_N': 0}  # measured f: PEN 81/12.5 GAP max 8.3 p90 8.0 CERCA 0
MEAS_HOMBRERA_M = {'PEN_N': 196, 'PEN_MM': 22.8, 'GAP_MAX_MM': 10, 'GAP_P90_MM': 9.5, 'ESTIRA_P90': 74, 'ESTIRA_P95': 7.0, 'CERCA_N': 0}  # measured m: PEN 163/19.0 GAP max 8.3 p90 7.9 ESTIRA 61.0/5.8 CERCA 0
MEAS_BRAZALES = {'PEN_N': 190, 'PEN_MM': 5.4, 'GAP_MAX_MM': 10, 'GAP_P90_MM': 4.2, 'CERCA_N': 0}  # measured f: PEN 158/4.5 GAP max 8.0 p90 3.5 CERCA 0
MEAS_BRAZALES_M = {'PEN_N': 10, 'PEN_MM': 2.0, 'GAP_MAX_MM': 11, 'GAP_P90_MM': 4.2, 'ESTIRA_P90': 38, 'ESTIRA_P95': 2.7, 'CERCA_N': 0}  # measured m: PEN 8/1.6 GAP max 8.4 p90 3.5 ESTIRA 30.9/2.2 CERCA 0
MEAS_SHORT = {'PEN_N': 165, 'PEN_MM': 11.3, 'GAP_MAX_MM': 17, 'GAP_P90_MM': 6.2, 'CERCA_N': 0}  # measured f: PEN 137/9.4 GAP max 13.5 p90 5.1 CERCA 0
MEAS_SHORT_M = {'PEN_N': 194, 'PEN_MM': 19.7, 'GAP_MAX_MM': 44, 'GAP_P90_MM': 6.4, 'ESTIRA_P90': 47, 'ESTIRA_P95': 25.5, 'CERCA_N': 1}  # measured m: PEN 161/16.4 GAP max 36.1 p90 5.3 ESTIRA 38.9/21.2 CERCA 1
MEAS_PETO_OSO = {'PEN_N': 1078, 'PEN_MM': 25.0, 'GAP_MAX_MM': 34, 'GAP_P90_MM': 16.2, 'ESTIRA_P90': 194, 'ESTIRA_P95': 9.9, 'CERCA_N': 0}  # measured f: PEN 898/25.0 GAP max 27.6 p90 13.5 ESTIRA 161.3/8.2 CERCA 0
MEAS_PETO_OSO_M = {'PEN_N': 1275, 'PEN_MM': 25.0, 'GAP_MAX_MM': 22, 'GAP_P90_MM': 2.9, 'ESTIRA_P90': 40, 'ESTIRA_P95': 9.0, 'CERCA_N': 0}  # measured m: PEN 1062/25.0 GAP max 18.2 p90 2.4 ESTIRA 33.3/7.5 CERCA 0
MEAS_FALDON = {'PEN_N': 196, 'PEN_MM': 25.0, 'GAP_MAX_MM': 79, 'GAP_P90_MM': 16.0, 'CERCA_N': 0}  # measured f: PEN 163/23.9 GAP max 65.2 p90 13.3 CERCA 0
MEAS_FALDON_M = {'PEN_N': 250, 'PEN_MM': 34.7, 'GAP_MAX_MM': 80, 'GAP_P90_MM': 16.0, 'ESTIRA_P90': 43, 'ESTIRA_P95': 23.9, 'CERCA_N': 0}  # measured m: PEN 208/28.9 GAP max 66.4 p90 13.3 ESTIRA 35.2/19.9 CERCA 0
MEAS_BOTAS = {
    "botas_cuero": {'PEN_N': 4, 'PEN_MM': 2.0, 'GAP_MAX_MM': 29, 'GAP_P90_MM': 8.8, 'CERCA_N': 0},  # measured f: PEN 0/0.0 GAP max 23.5 p90 7.3 CERCA 0
    "botas_cuero_altas": {'PEN_N': 34, 'PEN_MM': 5.0, 'GAP_MAX_MM': 29, 'GAP_P90_MM': 7.8, 'CERCA_N': 0},  # measured f: PEN 28/4.1 GAP max 23.4 p90 6.5 CERCA 0
    "botas_cuero_rodilla": {'PEN_N': 92, 'PEN_MM': 7.7, 'GAP_MAX_MM': 29, 'GAP_P90_MM': 8.4, 'CERCA_N': 0},  # measured f: PEN 76/6.4 GAP max 23.6 p90 7.0 CERCA 0
}
MEAS_BOTAS_M = {'PEN_N': 90, 'PEN_MM': 5.4, 'GAP_MAX_MM': 36, 'GAP_P90_MM': 12.8, 'ESTIRA_P90': 29, 'ESTIRA_P95': 6.0, 'CERCA_N': 0}  # measured m: PEN 75/4.5 GAP max 29.9 p90 10.6 ESTIRA 23.5/5.0 CERCA 0

PIEZAS = {
    "jubon": jubon,
    "jubon_corse": lambda ctx: jubon(ctx, SEED_CORSE, "jubon_corse"),
    "jubon_top": lambda ctx: jubon(ctx, SEED_TOP, "jubon_top"),
    "jubon_chaleco": lambda ctx: jubon(ctx, SEED_CHALECO, "jubon_chaleco"),
    "peto_cuero_oso": peto_cuero_oso,
    "brazales_cuero": brazales_cuero,
    "hombrera_cuero": hombrera_cuero,
    "faldon_tiras": faldon_tiras,
    "short_cuero": short_cuero,
    "botas_cuero": botas_cuero,
    "botas_cuero_altas": lambda ctx: botas_cuero(ctx, SEED_BOTAS_ALTAS, "botas_cuero_altas"),
    "botas_cuero_rodilla": lambda ctx: botas_cuero(ctx, SEED_BOTAS_RODILLA, "botas_cuero_rodilla"),
}
FAMILIAS = {"cuero": tuple(PIEZAS), "cuero_jubon": ("jubon", "jubon_corse", "jubon_top", "jubon_chaleco"), "cuero_oso": ("peto_cuero_oso", "faldon_tiras"),
            "cuero_brazos": ("brazales_cuero", "hombrera_cuero"),
            "cuero_piernas": ("short_cuero", "botas_cuero", "botas_cuero_altas", "botas_cuero_rodilla")}       # sheets: hoja.CUERO
SOLO_MUJER = ("jubon_corse", "jubon_top", "jubon_chaleco", "botas_cuero_altas", "botas_cuero_rodilla")     # the man has one jerkin and one pair of boots
