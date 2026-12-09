"""Proven cloth pieces of the workshop (TALLER.md 1, Tela). Each is a function fn(ctx) -> [Pieza] that WRAPS the approved set code
(peregrino_sanador, custodia_sanador) instead of copying it: the old function builds the geometry, this module adds what the library
needs around it (part tags, riders, the seated key, the limits the piece declares, a known host and the man's heights).

    falda_tunica        Peregrino tunic skirt: yoke, two panels, hip slits, slit rims, hem band, front band (short/long, slits or closed)
    falda_plisada       Custodia pleated skirt over its yoke (mini / short)
    estola              Peregrino stole: one band per side from the neck over the bodice, hanging over the belt line to mid-thigh
    muceta              Peregrino mozzetta: the round capelet over the shoulders (collar band, rolled hem, buttons, border, badge)
    manga               Peregrino sleeves: detached (cuff + silver top band) and bell, or silver armlets
    tabardo             Custodia tabard: small front one (default) or the big front + back pair (worst case), hung under the corselet
    PIEZAS / FAMILIAS   registry the bench reads (taller_prueba.py pieza=<name|family>)

Heights are the woman's metres; for the man `ctx.dz` (crotch) lifts the legs' and `_dz_neck` (neck) the chest's. The source code keeps its
heights in module globals: `parchear` swaps them for the length of a build and puts them back. Numbers are the sets' (nothing changed).
"""
import contextlib
import math
import os
import sys
from types import SimpleNamespace

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import numpy as np  # noqa: E402

import banador_f as bf  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import custodia_sanador as cs  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import peregrino_sanador as ps  # noqa: E402
from taller import comunes  # noqa: E402
from taller.comunes import MAT, Pieza  # noqa: E402

NMAT = 40                                   # material slots of a source set (28 and 26): the face ids their code writes
NECK_F = 1.3989934                            # m: the woman's Neck bone head height (humano_f): the chest's heights are hers, the man's neck differs

# the sets' skin-cloth hosts the pieces ride on (the Peregrino's linen, the Custodia's white linen and silk lining)
SKIRT_YOKE_EASE = 0.0026                    # m: yoke ease over the skin (both sets: ps.legs / cs.legs)
YOKE_HUMP = 0.945                           # m: the hip bump the yoke carries (both sets: `extra` of their legs)
YOKE_HUMP_AMP, YOKE_HUMP_W = 0.0012, 0.02   # m: its height and width
HM_BOTTOM = 0.45                            # m: bottom of the hanging map (the sets' legs(): the shell rows must be the same)
PEREGRINO_COLOUR = "sky"                    # the base look (seed 0)


@contextlib.contextmanager
def parchear(mod, **vals):
    """Swap module globals of the source set for the length of a build (heights lifted to the man), then put them back."""
    old = {k: getattr(mod, k) for k in vals}
    for k, v in vals.items():
        setattr(mod, k, v)
    try:
        yield
    finally:
        for k, v in old.items():
            setattr(mod, k, v)


def _dz_neck(ctx):
    """How much higher the character's neck is than the woman's (the chest's heights are hers)."""
    return 0.0 if ctx.fem else float(ctx.C.B["Neck"][2]) - NECK_F       # exactly 0 for her: a residue would move her result


def _meas(ctx, woman, man):
    """Per-piece limits: the woman's, plus the man's looser ones (declared where each is defined) when the body is his."""
    return woman if ctx.fem else {**woman, **man}


def llaves(ctx):
    """The body keys the bench drives (ctx.bust of 35, 70 and 100: the bust chain; the man's `pesada`): a cloth piece carries only these, so
    its hosts are shaped for them and not for the 34 keys of the body (a bodice takes minutes per key). The vertices are the same."""
    return sorted(set().union(*(ctx.bust(b) for b in (35, 70, 100))))


def tabla_mats(kind):
    """Bench materials of a source set's face ids: a list of NMAT materials (flat colours; the dyed cloth reads blue, the trims
    silver or gold, the lining cream) so the tiles show the seams and the cloth's two sides."""
    b = comunes.bench_mats()
    d = {}
    if kind == "ps":
        d.update({ps.LEA: "cuero", ps.EDGE: "cuero2", ps.SILVER: "plata", ps.LEA2: "cuero2", ps.LINEN: "tela", ps.SILK: "papel",
                  ps.SILVER_TRIM: "plata", ps.GLASS: "vidrio", ps.BOOK_LEA: "cuero2", ps.PAPER: "papel", ps.LEAF: "hoja",
                  ps.EM_STOLE: "tela", ps.GLOVE_SILK: "tela", ps.MOZ_BORDER: "plata", ps.MOZ_EMBLEM: "plata", ps.DRESS_BAND: "plata"})
        for c in ps.COLOUR_NAMES:
            d.update({ps.DYED_SLOTS[c]: "tela2", ps.FACING_SLOTS[c]: "tela", ps.HEM_SLOTS[c]: "plata"})
    else:
        d.update({cs.LEA: "cuero", cs.EDGE: "cuero2", cs.GOLD: "oro", cs.LEA2: "cuero2", cs.LINEN: "tela", cs.SILK: "papel",
                  cs.GOLD_TRIM: "oro", cs.GLASS: "vidrio", cs.BRASS: "oro", cs.BOOK_LEA: "cuero2", cs.PAPER: "papel",
                  cs.CORSET_LEA: "cuero2", cs.GLOVE_SILK: "tela", cs.LINEN_FACING: "tela"})
        for n in cs.ACCENT_NAMES:
            d.update({cs.ACCENT_SLOTS[n]: "tela2", cs.EMBLEM_SLOTS[n]: "tela2", cs.EMBLEM_SMALL_SLOTS[n]: "tela2"})
    return [b[MAT[d.get(i, "tela")]] for i in range(NMAT)]


def yugo(mod, ctx, mat, top, out):
    """The sets' fitted pelvic yoke (ps.legs / cs.legs, same call): the host a skirt rides on. top: its upper edge, the woman's metres."""
    skin, C = ctx.skin, ctx.C
    NP = bf.vnormals(skin.P0, skin.T)
    keep = bf.BORDER_SMOOTH
    yoke = mod.YokeLayer(skin, C.M, cl.cut_shorts(C, dict(top=top - C.M["crotch"], in_=mod.YOKE_IN, out=out)),
                         SKIRT_YOKE_EASE, torso=True, split=False, trim=0, seams=(C.side,), mats=(mat, mat),
                         extra=lambda G: YOKE_HUMP_AMP * np.exp(-((G[:, 2] - (YOKE_HUMP + ctx.dz)) / YOKE_HUMP_W) ** 2))
    bf.BORDER_SMOOTH = keep
    yoke.wall_mat = mat
    yoke.part_tag = "yoke"
    yoke.shape(skin.P0, NP)
    return yoke


# ---------------------------------------------------------------- Falda

# What the sit march and the shape tests are told about the Peregrino's skirt: front/back panels are two components by design (the
# slits run between them), measured on the approved peregrino_f.blend (see TUNICA_MEAS).
SIT_TUNICA = ("skirt", ("slit_rim", "hem_band", "front_band"), ("yoke",))
# Measured on this build (f, 6 poses) and on the approved peregrino_f.blend with the same bench: the front and back panels are two components
# by design (2 in the kit); GAP p90 35.4 (kit 34.7-35.3; the closed variant 39.4); BORDE p95 8.9 abajo / 13.2 sentada (kit 8.8 / 11.0: the
# short and long kit seeds differ); TIRAS p99 7.6 sentada (kit 7.30, hem band 10.1); SOLAPA 708 sentada (kit 1383) stays under the default.
TUNICA_MEAS = {"GAP_P90_MM": 40.0, "TIRAS_COMP@skirt": 2, "BORDE_P95_MM@skirt": 14.0, "TIRAS_ARISTA@skirt": 8.0}
TUNICA_MEAS_M = {"GAP_P90_MM": 46.0, "TIRAS_ARISTA@skirt": 10.0}           # the man's skirt measures GAP p90 40.5 (45.2 the closed one, b100) and seated strips 9.23
# The Custodia's own seated drape (a plain lap ray, custodia_sanador.sit_drape) measured GAP p90 24.3 / BORDE 2.6 / TIRAS 3.75; the library lays
# every skirt with sentada.sit_march, which on this pleated skirt measures 39.6 / 4.85 / 5.86 seated. The Peregrino's approved skirt, laid by
# the same march, measures worse (GAP p90 27.9 seated and 35 at b100, BORDE 11.0, TIRAS 7.3), so the limits stay between the two.
# ESTIRA p95 55.06 at b100 in guardia (default 55): the pleats stretch with the hips; a margin, nothing visible.
PLISADA_MEAS = {"GAP_P90_MM": 40.0, "BORDE_P95_MM@skirt": 5.0, "TIRAS_ARISTA@skirt": 6.0, "ESTIRA_P95": 58.0}
PLISADA_MEAS_LARGA = {"GAP_P90_MM": 50.0}                           # the lower hem (short_pleated, 0.665 m) spreads wider on the seat: measured GAP p90 47.8 seated
PLISADA_MEAS_M = {"BORDE_P95_MM@skirt": 6.5, "TIRAS_ARISTA@skirt": 8.5}     # the man's seated wing is longer (measured 6.16 / 7.89)


LARGO_HEM_F = dict(long=0.34, ankle=0.16)    # m: the woman's heights of a mid-calf (knee bone 0.54) and an ankle-length hem; the man's follow his leg (comunes.leg_z)
LARGO_NV = dict(long=26, ankle=30)           # vertical rows belt to hem: the longer cloth needs more
TUNICA_MEAS_LARGO = {"GAP_P90_MM": 120.0, "GAP_MAX_MM": 163.0, "SOLAPA_N@skirt": 1200}      # the long habit hangs far from the legs by design: measured on the man's 8 seeds (6 poses) GAP p90 107.7 (ankle, b100), max 148.3 seated, up-facing faces 978 seated; +10-20 %
LARGO_SIT = dict(seat_anchor=True, seat_spread=0.1, seat_droop=0.5, seat_drop_max=0.10, seat_flare=0.6, outer_hang=True, outer_hang_w=0.13, outer_pull=0.5, outer_floor_drop=0.12, blend_y=0.09)    # seated: a long habit gathers by the seat (never past 10 cm under it), its sides hang no lower than 12 cm under the seat, and the front and back marches are crossfaded over 9 cm at the side seams (SIT_SKIRT: the short skirt's numbers)
LARGO_SLIT_TOP_F = 0.74                      # m: a long habit's side slits start at mid-thigh (the short ones at the hip bone): walking room, not a skirt's opening


def falda_tunica(ctx, dress="mid_thigh", slits=True):
    """The Peregrino's A-line tunic skirt (ps.tunic_skirt) on its yoke: dress mid_thigh | short (the seed tables' cfg_l) | long (mid-calf)
    | ankle, with the two hip slits and their rolled rims or closed (the slits' opening 0 and no rims). Heights lifted to the man by ctx.dz
    (long/ankle: warped between his foot and knee, comunes.leg_z). The Pieza keeps the rest skirt's BVH (`bvh`) and a hang map over it (`hm`)."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    ghost = gu.Ghost(skin)
    cfg = dict(dress=dress, colour=PEREGRINO_COLOUR)
    shift = dict(SKIRT_HEM_Z={k: v + dz for k, v in ps.SKIRT_HEM_Z.items()}, SKIRT_SLIT_TOP_Z=ps.SKIRT_SLIT_TOP_Z + dz)
    if dress in LARGO_HEM_F:
        up, _ = comunes.leg_z(ctx)
        hem = float(up(LARGO_HEM_F[dress]))
        shift["SKIRT_HEM_Z"] = dict(shift["SKIRT_HEM_Z"], **{dress: hem})
        shift["SKIRT_NV"] = dict(ps.SKIRT_NV, **{dress: LARGO_NV[dress]})
        shift["SKIRT_SLIT_TOP_Z"] = LARGO_SLIT_TOP_F + dz
    if not slits:
        shift["SKIRT_SLIT_HALF_OPEN"] = 0.0
    with parchear(ps, **shift):
        yoke = yugo(ps, ctx, ps.DYED_SLOTS[PEREGRINO_COLOUR], ps.YOKE_TOP + dz, ps.YOKE_OUT)
        hm = cj.hang_map(C, skin, ps.SKIRT_TOP + dz, HM_BOTTOM, yoke)      # NOT lower: the source's shell function rebuilds its map to 0.45 for every body key (rows must match)
        skirt, rim, hem, band = ps.tunic_skirt(C, skin, yoke, hm, ps.SKIRT_TOP + dz, cfg)
    for D, tag in ((skirt, "skirt"), (rim, "slit_rim"), (hem, "hem_band"), (band, "front_band")):
        D.part_tag = tag
    decos = [skirt, rim, hem, band] if slits else [skirt, hem, band]
    name = "falda_tunica" + ("" if dress == "mid_thigh" else "_" + {"short": "corta", "long": "larga", "ankle": "tobillo"}[dress]) + ("" if slits else "_cerrada")
    pz = Pieza(name, [yoke, ghost], decos, keys=llaves(ctx), meas=_meas(ctx, TUNICA_MEAS, {**TUNICA_MEAS_M, **(TUNICA_MEAS_LARGO if dress in LARGO_HEM_F else {})}), sit=SIT_TUNICA, mats=tabla_mats("ps"), layer_tags=[(yoke, "yoke")],
               wrap=lambda: parchear(ps, **shift), ofrece={"cinto_arriba": ps.SKIRT_TOP + dz})
    pz.bvh, tris = comunes.bvh_de(skirt)
    pz.sit_over = LARGO_SIT if dress in LARGO_HEM_F else None
    pz.hm = cj.hang_map(C, skin, ps.SKIRT_TOP + dz, HM_BOTTOM, SimpleNamespace(cl=SimpleNamespace(T=np.array(tris)), base=[skirt.V]))    # her hips' hull + the skirt's shell: where hangings rest
    return [pz]


def falda_plisada(ctx, hem="mini_pleated"):
    """The Custodia's closed white pleated skirt (cs.pleated_skirt) over its yoke: hem mini_pleated (mid-thigh) | short_pleated."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    ghost = gu.Ghost(skin)
    yoke = yugo(cs, ctx, cs.SILK, cs.YOKE_TOP + dz, cs.YOKE_OUT)
    hm = cj.hang_map(C, skin, cs.SKIRT_TOP + dz, HM_BOTTOM, yoke)
    skirt = cs.pleated_skirt(C, skin, yoke, hm, cs.SKIRT_TOP + dz, cs.SKIRT_HEM_Z[hem] + dz)
    name = "falda_plisada" + ("" if hem == "mini_pleated" else "_larga")
    return [Pieza(name, [yoke, ghost], [skirt], keys=llaves(ctx), meas=_meas(ctx, PLISADA_MEAS if hem == "mini_pleated" else {**PLISADA_MEAS, **PLISADA_MEAS_LARGA}, PLISADA_MEAS_M), sit=("skirt", (), ("yoke",)), mats=tabla_mats("cs"),
                  layer_tags=[(yoke, "yoke")], ofrece={"cinto_arriba": cs.SKIRT_TOP + dz})]


# ---------------------------------------------------------------- hosts of the chest pieces (known mannequins, built as the sets do)

def corpino_ps(ctx):
    """The Peregrino's closed round-neck bodice (ps.chest's closed_ref) that the stole and the capelet lie on. For the man the bodice's
    bottom and belt line are lifted by ctx.dz and the bust folds are left out (they are the woman's bust)."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    mat = ps.DYED_SLOTS[PEREGRINO_COLOUR]
    NP = bf.vnormals(skin.P0, skin.T)
    with parchear(ps, BODICE_BOT=ps.BODICE_BOT + dz, BELT=dict(ps.BELT, z=ps.BELT["z"] + dz)):
        bodice = ps._layer_with_zone_refine(
            lambda: ps.BodiceLayer(skin, C.M, ps.cut_bodice(C), ps.BODICE_EASE, torso=True, split=False, trim=0, mats=(mat, mat),
                                   extra=None, hipf=C.M["hipf"], fold_fn=ps.bodice_folds(C) if ctx.fem else None), [])
        bodice.wall_mat = mat
        bodice.part_tag = "bodice"
        bodice.shape(skin.P0, NP)
    return bodice


def corselete_cs(ctx):
    """The Custodia's closed bodice and the cream corselet over it (cs.chest's closed_ref and cors): what the tabard hangs from.
    Returns (bodice, corselet)."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    cfg = dict(cs.BASE_CHEST)
    NP = bf.vnormals(skin.P0, skin.T)
    with parchear(cs, BODICE_BOT=cs.BODICE_BOT + dz):
        bodice = cs._layer_with_zone_refine(
            lambda: cs.BodiceLayer(skin, C.M, cs.cut_bodice(C, cfg, closed_only=True), cs.BODICE_EASE, torso=True, split=False, trim=0,
                                   mats=(cs.LINEN, cs.LINEN), extra=cs.bodice_collar_relief(C, dict(cfg, neck="keyhole")), neck="closed",
                                   hipf=C.M["hipf"], closed_ref=None, fold_fn=cs.bodice_folds(C, dict(cfg, neck="keyhole")) if ctx.fem else None,
                                   z_cord_ref=float(C.B["Neck"][2]) + cs.COLLAR_CORD_Z_OFF), [])
        bodice.wall_mat = cs.LINEN
        bodice.part_tag = "bodice"
        bodice.shape(skin.P0, NP)
    cors = cs.CorseletLayer(skin, C.M, cs.cut_corselet(C), cs.CORSET["ease"], torso=True, split=False, trim=0, seams=(),
                            mats=(cs.CORSET_LEA, cs.CORSET_LEA), extra=None, bodice=bodice, C=C)
    cors.wall_mat = cs.CORSET_LEA
    cors.off = cors.off + cs.CORSET["lift"]
    cors.part_tag = "corselet"
    cors.shape(skin.P0, NP)
    return bodice, cors


def _renombrar(car, names):
    """The set's part tags of a gr.Car (ranges and per-vertex part_map) renamed to the library's; the part_map as ranges after them."""
    out = [(a, b, names[t]) for a, b, t in getattr(car, "part_ranges", ()) if t in names]
    pm = sorted(getattr(car, "part_map", {}).items())
    i = 0
    while i < len(pm):
        j = i
        while j + 1 < len(pm) and pm[j + 1][0] == pm[j][0] + 1 and pm[j + 1][1] == pm[i][1]:
            j += 1
        if pm[i][1] in names:
            out.append((pm[i][0], pm[j][0] + 1, names[pm[i][1]]))
        i = j + 1
    car.part_ranges = out


# ---------------------------------------------------------------- Estola

# Stole heights are the woman's: the hanging cut, the belt line and the skirt top it is offset from move with the crotch.
ESTOLA_GAP_M = 0.030    # m: the man's thighs stand further forward than the woman's: the stole's rows under the belt stand this much more over the skirt (the blue showed through it)


def _shift_estola(ctx):
    dz = ctx.dz
    return dict(STOLE_SKIRT_GAP=ps.STOLE_SKIRT_GAP + (0.0 if ctx.fem else ESTOLA_GAP_M), STOLE_BOT_Z=ps.STOLE_BOT_Z + dz, SKIRT_TOP=ps.SKIRT_TOP + dz, BELT=dict(ps.BELT, z=ps.BELT["z"] + dz),
                STOLE_POSED_Z0=ps.STOLE_POSED_Z0 + _dz_neck(ctx))


# Same stole as the approved peregrino_f.blend (its chest piece measures, with the belt, pouch and sleeves around it: CERCA 7-9 islands / 7.2 mm,
# GAP max 155.5-158.9 at b100, ESTIRA p90 227-228, BORDE stole 15.0-15.2). Measured alone on its bodice: CERCA 2 islands / 7.2 (the two bands bridge
# the bust by design, STOLE_CLOSE), GAP max 157.5, ESTIRA 297.6 (p90 over fewer edges: the stole's own and the bodice's), BORDE 15.6 b100.
ESTOLA_MEAS = {"CERCA_N": 2, "CERCA_MM": 7.5, "GAP_MAX_MM": 165.0, "ESTIRA_P90": 310.0, "BORDE_P95_MM@stole": 16.5}
# The man at b100 is his `pesada` key: the belly pushes the lower stole 47-48 mm off the body (GAP p90) and an island sits 29 mm away; at b0 it
# is under the default. No approved kit measures a man; the tile shows the stole hanging along the body.
ESTOLA_MEAS_M = {"GAP_P90_MM": 50.0, "CERCA_MM": 30.0}


ESTOLA_CORTA_BAJO_CINTO = 0.10     # m: a short stole ends this far under the belt line (the long one at mid-thigh stuck out over the lap, seated)


def estola(ctx, host=None, sobre=(), corta=False):
    """The Peregrino's white stole (ps.stole_parts): a band per side from the neck bridging the bust, hanging over the belt line as its
    own sheet to a straight cut at mid-thigh with a silver fringe. Lies on its bodice host; needs a belt line and a skirt below it.
    `sobre`: Piezas worn over the bodice under the stole (a habit, a tabard): the hanging part takes the outermost of them. `corta`: it ends
    ESTOLA_CORTA_BAJO_CINTO under the belt (over a tabard and a long habit)."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    ghost = gu.Ghost(skin)
    shift = _shift_estola(ctx)
    if corta:
        shift["STOLE_BOT_Z"] = shift["BELT"]["z"] - ESTOLA_CORTA_BAJO_CINTO
    bodice = host or corpino_ps(ctx)
    with parchear(ps, **shift):
        hm = cj.hang_map(C, skin, ps.BELT["z"] + 0.020, 0.18, _casco(bodice, *sobre) if sobre else bodice)
        sheets, _ = ps.stole_parts(C, skin, bodice, hm)
    n_sheet = 2 * ps.STOLE_NU * len(ps._stole_zs(C))        # the shell's two faces; the silver fringe strands come after
    for F in sheets:
        F.part_tag = "stole"
        F.part_ranges = [(n_sheet, len(F.V), "fringe")]     # a rider: the seated march carries the strands with the cut edge they hang from
    return [Pieza("estola", [bodice, ghost], sheets, keys=llaves(ctx), meas=_meas(ctx, ESTOLA_MEAS, ESTOLA_MEAS_M), sit=("stole", ("fringe",), ()), mats=tabla_mats("ps"),
                  layer_tags=[(bodice, "bodice")], wrap=lambda: parchear(ps, **shift), needs=("corpino", "cinto"))]


# ---------------------------------------------------------------- Muceta

MOZ_SH_BASE = (1.348, 1.364)        # m: the literal heights of the capelet's shoulder base in ps._mozzetta_panel (lerp(1.348, 1.364, ..)): lifted to the man
# The rigid capelet has no `libre` (it is a plate), so the plate limits apply, but what penetrates is the closed bodice that hosts it
# (bodice 106-243 of 106-335, cape 76-79, trim 13-17). The approved peregrino_pecho kit (bodice + mozzetta + sleeves) measures PEN 621-954
# and ESTIRA 227/17-18 on the same bodice, so these sit well under it.
MUCETA_MEAS = {"PEN_N": 340, "PEN_MM": 26.0, "ESTIRA_P90": 210.0, "ESTIRA_P95": 13.0}
MUCETA_MEAS_M = {"ESTIRA_P95": 14.0}       # the man's host bodice measures 13.3-13.4 at pesada (the woman's is 12.5-12.6)


def _shift_muceta(ctx):
    d = _dz_neck(ctx)
    return {k: getattr(ps, k) + d for k in ("MOZZETTA_COLLAR_Z_BACK", "MOZZETTA_FRONT_Z", "MOZZETTA_SIDE_Z", "MOZZETTA_BACK_Z")}


def muceta(ctx, host=None):
    """The Peregrino's mozzetta (ps.build_mozzetta): a short round capelet over the shoulders with a standing neck band, a rolled hem,
    five buttons, a silver border and a badge on the back. Built over its bodice host in the arms-down hull; rigid (no `libre`)."""
    skin, C = ctx.skin, ctx.C
    ghost = gu.Ghost(skin)
    bodice = host or corpino_ps(ctx)
    d = _dz_neck(ctx)
    orig_lerp = ps.lerp
    car = ps.gr.Car(ghost, skin.warm < 0.3)
    car.clear, car.rounds = 0.0, 0         # the sets' mozzetta: the capelet mould as built, no clearance pass
    with parchear(ps, lerp=lambda a, b, t: orig_lerp(a + d, b + d, t) if isinstance(a, float) and isinstance(b, float) and (a, b) == MOZ_SH_BASE else orig_lerp(a, b, t), **_shift_muceta(ctx)):
        ps.build_mozzetta(car, skin, C, ctx.body, ctx.rig, bodice)
    _renombrar(car, {"mozzetta": "cape", "mozzetta_buttons": "moz_buttons", "mozzetta_trim": "moz_trim"})
    return [Pieza("muceta", [bodice, ghost], [car.bind()], keys=llaves(ctx), meas=_meas(ctx, MUCETA_MEAS, MUCETA_MEAS_M), mats=tabla_mats("ps"), layer_tags=[(bodice, "bodice")],
                  needs=("corpino",))]


# ---------------------------------------------------------------- Manga

MANGA_MEAS = {}
# The man at b100 is his `pesada` key: arms bulge 61-79 mm into the sleeves (b0 stays under 45), nothing visible in the tile. No approved kit measures
# a man, so this is a declared tolerance, not a reference number.
MANGA_MEAS_M = {"PEN_MM": 80.0}


def manga(ctx, mode="detached"):
    """The Peregrino's sleeves (ps.sleeves): detached (silver top band, cuff, `libre` from the elbow) or bell. The arm radius is
    measured by rays on the body, so nothing is lifted for the man."""
    skin, C = ctx.skin, ctx.C
    ghost = gu.Ghost(skin)
    car = ps.gr.Car(ghost, skin.warm > 0.3)
    ps.sleeves(car, skin, C, dict(sleeves=mode, colour=PEREGRINO_COLOUR))
    _renombrar(car, {"sleeves": "sleeve", "sleeve_top_band_L": "sleeve_band", "sleeve_top_band_R": "sleeve_band",
                     "armlet_L": "sleeve_armlet", "armlet_R": "sleeve_armlet"})
    return [Pieza("manga" if mode == "detached" else "manga_campana", [ghost], [car.bind()], keys=llaves(ctx), meas=_meas(ctx, MANGA_MEAS, MANGA_MEAS_M), mats=tabla_mats("ps"))]


# ---------------------------------------------------------------- Tabardo

# Measured on this build (f): TABLA flecha 14.2 abajo / 34.8 paso, BORDE 10.1 abajo / 12.8 guardia, the same as the approved custodia_f.blend (14.2, 34.8,
# 12.8). ESTIRA p90 301 at b100 is the mannequin's closed bodice (identical for the small and the knee tabard; the approved kit's bodice measures
# 187.6 with its keyhole cut, 227 for the Peregrino's), not the tabard: the host is part of the object, so the limit is the host's.
TABARDO_MEAS = {"ESTIRA_P90": 310.0}


def _casco(cors, *piezas):
    """A layer's rest shell (the corselet, a bodice) plus Piezas' rest sheets (skirt, rims, bands, tabards) as one `under` for cj.hang_map:
    what hangs over a habit takes the outermost of all (the corselet's alone left the A-line habit outside the tabard: only patches showed)."""
    G, T = [np.asarray(cors.base[0])], [np.asarray(cors.cl.T)]
    n = len(G[0])
    for F in [F for pz in piezas for F in pz.decos]:
        if not getattr(F, "f", None) or not len(getattr(F, "V", ())):
            continue
        tris = comunes.bvh_de(F)[1]
        G.append(np.asarray(F.V))
        T.append(np.asarray(tris) + n)
        n += len(F.V)
    return SimpleNamespace(cl=SimpleNamespace(T=np.vstack(T)), base=[np.vstack(G)])


def tabardo(ctx, kind="small", sobre=None):
    """The Custodia's tabard (cs.hang_tabard) under its corselet: `small` (default, 11 cm front point) or `knee` (22 cm front and 28 cm
    back, the worst case: it covers a lot). Hangs from the corselet's lower edge, tucked under it; needs that host. `sobre`: the skirt Pieza
    worn under it (a falda_tunica habit): the tabard then hangs over that skirt's shell, not over the legs."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    ghost = gu.Ghost(skin)
    cfg = dict(cs.BASE_CHEST, tabard=kind, accent="white_gold")
    shift = dict(TABARD_TOP_Z=cs.TABARD_TOP_Z + dz, TABARD_BOT_Z={k: v + dz for k, v in cs.TABARD_BOT_Z.items()})
    bodice, cors = corselete_cs(ctx)
    with parchear(cs, **shift):
        hm = cj.hang_map(C, skin, cs.TABARD_TOP_Z + 0.006, 0.16, cors if sobre is None else _casco(cors, sobre))
        sheets = [cs.hang_tabard(C, skin, cors, hm, "front", cfg)]
        if kind in ("knee", "long"):
            sheets.append(cs.hang_tabard(C, skin, cors, hm, "back", cfg))
    return [Pieza("tabardo" if kind == "small" else "tabardo_" + kind, [bodice, cors, ghost], sheets, keys=llaves(ctx), meas=TABARDO_MEAS,
                  sit=("tabard", (), ()), mats=tabla_mats("cs"), layer_tags=[(bodice, "bodice"), (cors, "corselet")],
                  wrap=lambda: parchear(cs, **shift), needs=("corselete",))]


# ---------------------------------------------------------------- Pechera (the Custodia's gold on bodice and corselet)

def pechera_cs(ctx, bodice, cors, cuello=True):
    """The Custodia's gold over her bodice and corselet (cs.chest's decos; author 2026-12-07: «más decoración en la parte superior de la
    túnica»): gold piping on the neckline, the round gold cord under the collar with seven flame appliques (`cuello`; a mozzetta covers
    them), the corselet's top and bottom cords, its filigree S-curves and its central flame. Rides on tabardo's bodice and corselet."""
    C, skin = ctx.C, ctx.skin
    decos = []
    ed = cs.bodice_edging(bodice, cs.NECK_PIPING_W, cs.GOLD_TRIM, t=cs.NECK_PIPING_T, z_min=C.z(0.85))
    if ed is not None:
        ed.part_tag = "neck_piping"
        decos.append(ed)
    if cuello:
        col = cs.collar_appliques(bodice, C, "keyhole")         # "keyhole": the closed ring under the collar and the flames' arc
        col.part_ranges = [(a, b, "collar_cord" if t == "collar_plate" else "collar_flame") for a, b, t in col.part_ranges]
        decos.append(col)
    cords = cs.corselet_cords(cors)
    cords.part_tag = "corselet_cord"
    fil = cs.corselet_filigree(cors, C)
    fil.part_tag = "filigree"
    decos += [cords, fil]
    flame = cs.corselet_decor(cors, C, skin)
    if flame is not None:
        flame.part_tag = "corselet_flame"
        decos.append(flame)
    return [Pieza("pechera", [bodice, cors], decos, keys=llaves(ctx), meas={}, mats=tabla_mats("cs"),
                  layer_tags=[(bodice, "bodice"), (cors, "corselet")], needs=("tabardo",))]


# ---------------------------------------------------------------- Corpino (the shared host of the chest pieces) and wrist bands

def corpino(ctx, rim=True, banda=True, brazos=True):
    """The Peregrino's closed bodice as a piece of its own, to share as the host of stole, capelet and belt (`comunes.unir` keeps it once):
    with the silver neck piping (and armholes when `brazos`: sleeves detached or none) and the silver-leaf band down the centre front."""
    skin, C, dz = ctx.skin, ctx.C, ctx.dz
    ghost = gu.Ghost(skin)
    bodice = corpino_ps(ctx)
    decos = []
    with parchear(ps, BELT=dict(ps.BELT, z=ps.BELT["z"] + dz)):
        if rim:
            ed = ps.bodice_edging(bodice, ps.NECK_PIPING_W, ps.SILVER_TRIM, t=ps.NECK_PIPING_T, z_min=C.z(0.85), include_armholes=brazos)
            if ed is not None:
                ed.part_tag = "ribete"
                decos.append(ed)
        if banda:
            band = ps.dress_band_bodice(bodice, C)
            band.part_tag = "front_band"
            decos.append(band)
    return [Pieza("corpino", [bodice, ghost], decos, keys=llaves(ctx), meas=_meas(ctx, MUCETA_MEAS, MUCETA_MEAS_M), mats=tabla_mats("ps"), layer_tags=[(bodice, "bodice")],
                  ofrece={"corpino": 1.0})]


def munequeras(ctx):
    """Polished silver wrist bands on the bare hands (ps.arms): the glove's own layer is cut away after the build (what the source does too)."""
    skin, C = ctx.skin, ctx.C
    NP = bf.vnormals(skin.P0, skin.T)
    L = cj.layer(skin, C, cj.cut_arm(C, ps.GLOVE), ps.GLOVE["ease"], NP, sharp=False, trim=0.0045, mats=(ps.GLOVE_SILK, ps.SILVER))
    L.wall_mat = ps.GLOVE_SILK
    D = ps.Deco(L)
    D.part_ranges = []
    for side in (1, -1):
        p, ax = cl.limb_point(C, "LowerArm", "Hand", ps.GLOVE["band_s"], side)
        b0 = len(D.v)
        for run, closed in D.ring(p, ax, n=40, reach=0.08):
            D.strap(run, closed, ps.GLOVE["band_w"], ps.SILVER, t=ps.GLOVE_BAND_T)
        D.part_ranges.append((b0, len(D.v), "wrist_band"))
    n_layer = L.cl.n + len(L.bidx)

    def sin_capa(ob, ctx_, pz):
        """Delete what the glove layer made: its vertices are the first `n_layer` of the source ids."""
        bm = bmesh.new()
        bm.from_mesh(ob.data)
        bm.verts.ensure_lookup_table()
        for v in [bm.verts[i] for i in np.flatnonzero(pz.used < n_layer)]:
            bm.verts.remove(v)
        bm.to_mesh(ob.data)
        bm.free()
    return [Pieza("munequeras", [L], [D], keys=llaves(ctx), meas={"GAP_MAX_MM": 12.0}, mats=tabla_mats("ps"), post=[sin_capa])]


PIEZAS = {
    "falda_tunica": falda_tunica,
    "falda_tunica_corta": lambda ctx: falda_tunica(ctx, dress="short"),
    "falda_tunica_cerrada": lambda ctx: falda_tunica(ctx, slits=False),
    "falda_tunica_corta_cerrada": lambda ctx: falda_tunica(ctx, dress="short", slits=False),
    "falda_tunica_larga": lambda ctx: falda_tunica(ctx, dress="long"),
    "falda_tunica_tobillo": lambda ctx: falda_tunica(ctx, dress="ankle"),
    "corpino": corpino,
    "munequeras": munequeras,
    "falda_plisada": falda_plisada,
    "falda_plisada_larga": lambda ctx: falda_plisada(ctx, hem="short_pleated"),
    "estola": estola,
    "muceta": muceta,
    "manga": manga,
    "manga_campana": lambda ctx: manga(ctx, "bell"),
    "tabardo": tabardo,
    "tabardo_knee": lambda ctx: tabardo(ctx, "knee"),
}
FAMILIAS = {"corpino": ("corpino",), "munequeras": ("munequeras",), "falda": ("falda_tunica", "falda_tunica_corta", "falda_tunica_cerrada", "falda_tunica_corta_cerrada", "falda_tunica_larga", "falda_tunica_tobillo",
                      "falda_plisada", "falda_plisada_larga"),
            "estola": ("estola",), "muceta": ("muceta",), "manga": ("manga", "manga_campana"), "tabardo": ("tabardo", "tabardo_knee")}
