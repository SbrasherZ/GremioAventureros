"""Plate pieces of the workshop (TALLER.md 1, Placas). Each is a function fn(ctx) -> [Pieza] that WRAPS the approved set code
(placas_caballero, the woman's Knight set approved 2026-11-30) instead of copying it: the source functions build the plates, this module
picks which of them make one piece, names their parts, adds the joint and seated keys, and declares the limits the bench holds them to.

    peto         cuirass (back, breast, plackart), gorget, shoulder straps and the padded arming hem under it
    hombreras    the layered pauldrons (cap + lames, the shield side bigger)
    codera       rerebrace, the lames each side of the cop and the couter (key Elbow_L/R)
    brazal       vambrace and the gauntlet's bell (cuff)
    guantelete   wrist lame, wrist pad, metacarpal plates and the finger plates
    faldar       fauld lames, plate belt, culet and the tassets (keys Sit_L/R of the lames)
    rodillera    cuisse, the lames each side of the cop and the knee (key Knee_L/R)
    grebas       greave, the boot's last and the sabaton lames
    yelmo        the open helm with its lifted visor. Hair: worn, it needs `armadura_casco.squash_hair` (placas_caballero.Wig.helm)
    PIEZAS / FAMILIAS   registry the bench reads (taller_prueba.py pieza=<name|placas>)

Rigid skinning is the source's (one bone per plate, the cops 50/50, the tassets' thigh share); `Pieza.post` adds Elbow_/Knee_ keys
(femenina_piernas.knee_keys with the source's skip_mat) and the tassets' Sit_L/R (sentada.sit_lames, attribute `sit`).
The bench has one flat material per slot of the source's table (`mats`), named as the source's so skip_mat finds them.

The set is the woman's. For the man `ajuste` lifts what is a woman's height for the length of a build (as tela.parchear does): the plates
are made of the body measured in each shape (Form), so what is absolute is the design heights of the torso grids (one landmark
warp: crotch and neck), TOP_C, the helm's centre HC and the boot's last. For her it changes nothing (the warp is not even installed).
"""
import contextlib
import os
import sys

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import femenina_piernas as fl  # noqa: E402
import guerrero_oso as go  # noqa: E402
import placas_caballero as pc  # noqa: E402
from taller import comunes, sentada, tela  # noqa: E402
from taller.comunes import Pieza  # noqa: E402
from taller.contexto import CROTCH_F  # noqa: E402

# ---------------------------------------------------------------- the woman's landmarks (humano_f), the man's are measured
NECK_F = tela.NECK_F                    # m: her Neck bone head (the chest's heights are hers)
FOOT_F = 0.0938                         # m: her Foot bone head height (the boot's last is hers); the man's foot is higher by the difference
HEAD_F = 1.575                          # m: her skull centre height (femenina_casco.HEAD_C), the helm's `HC`
WARP_TOP = 3.0                          # m: above the neck the warp keeps her spacing (nothing is built that high)

# material table: the source's slot order (LEATHER .. PAD) and names (mats()), flat colours for the contact sheet only
MAT_NAMES = ("cuero", "ribete", "acero", "hebilla", "malla", "tela2", "bronce", "oscuro", "tela", "borde", "acolchado")
MAT_RGB = ((0.30, 0.19, 0.11), (0.20, 0.12, 0.07), (0.62, 0.64, 0.68), (0.45, 0.42, 0.38), (0.35, 0.35, 0.38), (0.46, 0.43, 0.36),
           (0.60, 0.50, 0.30), (0.20, 0.21, 0.24), (0.22, 0.30, 0.55), (0.82, 0.84, 0.88), (0.30, 0.30, 0.34))
SKIP_ELBOW = ("placas_malla", "placas_ribete")                          # finish(): the mail and its trim bend as skin
SKIP_KNEE = ("placas_acolchado", "placas_tela2", "placas_ribete")       # finish(): the padded stockings and their trim


def placas_mats():
    """One flat material per slot of the source's table, named placas_<name> (the names knee_keys' skip_mat reads)."""
    out = []
    for n, rgb in zip(MAT_NAMES, MAT_RGB):
        m = bpy.data.materials.get("placas_" + n) or bpy.data.materials.new("placas_" + n)
        m.diffuse_color = rgb + (1.0,)
        out.append(m)
    return out


# ---------------------------------------------------------------- the man: heights of the woman lifted

def landmarks(ctx):
    """Her heights -> the character's: (xs, ys) of a piecewise-linear warp, floor, crotch, neck base, and above it her spacing."""
    return (0.0, CROTCH_F, NECK_F, WARP_TOP), (0.0, float(ctx.C.M["crotch"]), float(ctx.C.B["Neck"][2]), float(ctx.C.B["Neck"][2]) + WARP_TOP - NECK_F)


@contextlib.contextmanager
def ajuste(ctx):
    """Her design heights on the man's body for the length of a build: Form.on_torso asks the body at the warped height (and ZS, the
    stations of its maps, cover the warped range), TOP_C, HC and the boot's last move with his neck, head and foot, and `humano_f`
    (what head_map looks up by name) is his body. For the woman: nothing is touched."""
    if ctx.fem:
        yield
        return
    xs, ys = landmarks(ctx)
    warp = lambda z: np.interp(z, xs, ys)                                        # noqa: E731
    dn, dfoot = float(ctx.C.B["Neck"][2]) - NECK_F, float(ctx.C.B["Foot"][2]) - FOOT_F
    keep = dict(ZS=pc.ZS, TOP_C=pc.TOP_C, HC=pc.HC, on_torso=pc.Form.on_torso, name=ctx.body.name, last=dict(go.LAST))
    on_torso = keep["on_torso"]
    pc.ZS = np.arange(warp(keep["ZS"][0]), warp(keep["ZS"][-1]) + 1e-9, keep["ZS"][1] - keep["ZS"][0])
    pc.TOP_C = keep["TOP_C"] + np.array((0.0, float(ctx.C.B["Neck"][1]) - 0.0479, dn))      # her Neck bone y: 0.0479
    pc.HC = keep["HC"] + np.array((0.0, float(ctx.C.B["Neck"][1]) - 0.0479, dn))
    pc.Form.on_torso = lambda self, t, z, push: on_torso(self, t, warp(z), push)
    go.LAST.update(top=keep["last"]["top"] + dfoot, pivot=(keep["last"]["pivot"][0], keep["last"]["pivot"][1] + dfoot))
    ctx.body.name = "humano_f"
    try:
        yield
    finally:
        ctx.body.name = keep["name"]
        go.LAST.update(keep["last"])
        pc.ZS, pc.TOP_C, pc.HC, pc.Form.on_torso = keep["ZS"], keep["TOP_C"], keep["HC"], on_torso


# ---------------------------------------------------------------- building blocks

def _meas(ctx, woman, man=None):
    return tela._meas(ctx, woman, man or {})


def _partes(K, names):
    """Part tags of a Kit's items, in the order the source added them (`armar` writes them in `parte`)."""
    lens = [len(w) for w in K.W]
    assert len(lens) == len(names), (len(lens), len(names))
    ends = np.cumsum(lens)
    K.part_ranges = [(int(e - n), int(e), nm) for e, n, nm in zip(ends, lens, names)]
    K.colgante_ranges = []


def _both(name, n=1):
    return [name] * (2 * n)                 # K.both adds the left one then the mirrored right one


def _juntas(prefix, skip):
    def f(ob, ctx, pz):
        fl.knee_keys(ob, ctx.rig, skip_mat=skip, prefix=prefix)
    return f


def _sit(ob, ctx, pz):
    """The tassets' Sit_L / Sit_R: the source reads `sit` (the tag of each lame) and the finish removes it."""
    K = next(D for D in pz.decos if isinstance(D, pc.Kit))
    tag = np.zeros(pz.n_all)
    tag[pz.at[id(K)]:pz.at[id(K)] + len(K.v)] = K.tag
    ob.data.attributes.new("sit", "FLOAT", "POINT").data.foreach_set("value", tag[pz.used])
    with ajuste(ctx), contextlib.nullcontext() if ctx.fem else tela.parchear(fl, pose_sit=ctx.poses["sentada"]):     # the source seats her; the man sits as the bench does
        sentada.sit_lames(ob, ctx.body, ctx.rig, ctx.skin)
    ob.data.attributes.remove(ob.data.attributes["sit"])


def _pieza(ctx, name, build, names, meas=None, post=(), keys=True, ofrece=None, needs=(), extra=(), pelo=None):
    """A Pieza of a Kit: build(K) adds the source's items (inside `ajuste`), names the part of each item; `extra` = [(deco, parts)] others."""
    pc.prepare(ctx.rig, ctx.skin, ctx.C)
    with ajuste(ctx):
        ghost = go.Ghost(ctx.skin)
        K = pc.Kit(ghost)
        more = build(K, ctx) or []
    _partes(K, names(K) if callable(names) else names)
    return [Pieza(name, [ghost], [K] + list(more), keys=tela.llaves(ctx) if keys is True else keys, meas=meas, mats=placas_mats(),
                  wrap=lambda: ajuste(ctx), ofrece=ofrece() if callable(ofrece) else ofrece, needs=needs, post=post, pelo=pelo)]


# ---------------------------------------------------------------- the pieces

def peto(ctx):
    """Cuirass: backplate, keeled breastplate over the bust, cusped plackart, gorget, shoulder straps, and the padded hem under it.
    Re-measured in every body shape (Form), copies the bust up to the metal threshold (SKILL 20.10)."""
    def build(K, ctx):
        pc.cuirass(K)
        K.add(pc.made(pc.arming_hem), pc.skin_w(K, ("Hips", "Spine", "Chest", "UpperChest")))
    return _pieza(ctx, "peto", build, ["backplate", "breastplate", "plackart", "gorget", "strap", "strap", "arming"], meas=_meas(ctx, PETO_MEAS, PETO_MEAS_M),
                  ofrece={"cuello": float(pc.TOP_C[2]) + (0.0 if ctx.fem else float(ctx.C.B["Neck"][2]) - NECK_F)})


def hombreras(ctx):
    """The layered pauldrons: a cap (Shoulder -> UpperArm gradient) and 3-4 lames 100 % UpperArm each side, the left (shield side) bigger."""
    def build(K, ctx):
        pc.pauldrons(K, ctx.skin)
    n = [k + 1 for k in pc.VAR["lames"]]
    return _pieza(ctx, "hombreras", build, ["pauldron"] * sum(n), meas=_meas(ctx, HOMBRERAS_MEAS, HOMBRERAS_MEAS_M),
                  ofrece=lambda: {"hombro": tuple(float(x) for x in pc.JOINT)}, needs=("peto",))


def codera(ctx):
    """Rerebrace, the lame each side of the couter (sliding under it as it turns) and the couter 50/50 UpperArm/LowerArm; key Elbow_L/R."""
    def build(K, ctx):
        K.both(pc.made(pc.rerebrace), {"UpperArm": 1.0})
        K.both(pc.made(pc.couter_lames(True)), {"UpperArm": 1.0})
        K.both(pc.made(pc.couter_lames(False)), {"LowerArm": 1.0})
        K.both(pc.made(pc.couter), {"UpperArm": 0.5, "LowerArm": 0.5})
    return _pieza(ctx, "codera", build, _both("rerebrace") + _both("couter_lame", 2) + _both("couter"), meas=_meas(ctx, CODERA_MEAS, CODERA_MEAS_M),
                  post=[_juntas("Elbow_", SKIP_ELBOW)], needs=("hombreras",), ofrece={"codo": float(ctx.C.B["LowerArm"][2])})


def brazal(ctx):
    """Vambrace (closed forearm, 100 % LowerArm) and the gauntlet's bell over its end (cuff); the bell is tucked under the couter."""
    def build(K, ctx):
        K.both(pc.made(pc.vambrace), {"LowerArm": 1.0})
        K.both(pc.made(pc.cuff), {"LowerArm": 1.0})
    return _pieza(ctx, "brazal", build, _both("vambrace") + _both("cuff"), meas=_meas(ctx, BRAZAL_MEAS, BRAZAL_MEAS_M), needs=("codera",))


def guantelete(ctx):
    """The hand: wrist lame, padded wrist, metacarpal plate with its knuckle lame and the finger plates (one bone each)."""
    def build(K, ctx):
        K.both(pc.made(pc.wrist_lame), {"Hand": 0.5, "LowerArm": 0.5})
        K.both(pc.made(pc.wrist_pad), lambda V, s: pc.wrist_w(K, V, s))
        K.both(pc.made(pc.metacarpal), {"Hand": 1.0})
        for f in pc.FINGERS:
            for k, nm in enumerate(f[1:]):
                K.both(pc.made(pc.phalanx(f[0], k)), {f[0] + nm: 1.0})
    return _pieza(ctx, "guantelete", build, _both("wrist", 2) + _both("metacarpal") + _both("phalanx", 15), meas=_meas(ctx, GUANTELETE_MEAS, GUANTELETE_MEAS_M),
                  needs=("brazal",))


def faldar(ctx):
    """Three fauld lames (Spine -> Hips), the culet, the belt on the second lame and the tassets (front 3 lames, hip 2 lames each side,
    the thigh's share of the cloth under them); key Sit_L/R lays each lame on its thigh."""
    def build(K, ctx):
        for k, w in enumerate(pc.FAULD_W):
            K.add(pc.made(pc.fauld_lame(k)), w)
        K.add(pc.made(pc.culet), {"Hips": 1.0})
        K.add(pc.made(pc.belt), pc.FAULD_W[1])
        for nm, (_, _, zz, part, tag) in pc.TASSET.items():
            for k in range(len(zz)):
                K.both(pc.made(pc.tasset(nm, k)), pc.tasset_w(K, part), tag + k)
    zf = lambda z: z if ctx.fem else float(np.interp(z, *landmarks(ctx)))      # noqa: E731
    return _pieza(ctx, "faldar", build, ["fauld"] * 3 + ["culet", "fauld_belt"] + _both("tasset", 5), meas=_meas(ctx, FALDAR_MEAS, FALDAR_MEAS_M),
                  post=[_sit], needs=("peto",), ofrece={"cinto_arriba": zf(pc.FAULD[0][0]), "cinto_abajo": zf(pc.FAULD[2][1])})


def rodillera(ctx):
    """Cuisse (100 % UpperLeg), the two lames each side of the knee (rigid, sliding under the cop) and the knee cop 50/50; key Knee_L/R."""
    def build(K, ctx):
        K.both(pc.made(pc.cuisse), {"UpperLeg": 1.0})
        for k in (1, 0):
            K.both(pc.made(pc.knee_lames(True, k)), {"UpperLeg": 1.0})
            K.both(pc.made(pc.knee_lames(False, k)), {"LowerLeg": 1.0})
        K.both(pc.made(pc.knee), {"UpperLeg": 0.5, "LowerLeg": 0.5})
    return _pieza(ctx, "rodillera", build, _both("cuisse") + _both("knee_lame", 4) + _both("knee"), meas=_meas(ctx, RODILLERA_MEAS, RODILLERA_MEAS_M),
                  post=[_juntas("Knee_", SKIP_KNEE)], needs=("faldar",), ofrece={"rodilla": float(ctx.C.B["LowerLeg"][2])})


def grebas(ctx):
    """Greaves (shin, front and back shells with buckled straps), the boot's last (go.last_boot) and the sabaton lames with the toe cap."""
    pc.prepare(ctx.rig, ctx.skin, ctx.C)
    with ajuste(ctx):
        ghost = go.Ghost(ctx.skin)
        keep = dict(go.LAST)
        go.LAST.update(top=0.175 + (0.0 if ctx.fem else float(ctx.C.B["Foot"][2]) - FOOT_F), ease=0.0044)    # feet(): the plates' boot sits lower
        try:
            car = go.Carrier(ghost, ctx.skin.wleg > 0.5)
            go.last_boot(car, ctx.skin, ctx.C)
            n_boot = len(car.V)
            pc.sabaton(car, ctx.skin, ctx.C)
        finally:
            go.LAST.update(keep)
        K = pc.Kit(ghost)
        K.both(pc.made(pc.greave), {"LowerLeg": 1.0})
    _partes(K, _both("greave"))
    car.part_ranges = [(0, n_boot, "boot"), (n_boot, len(car.V), "sabaton")]
    return [Pieza("grebas", [ghost], [K, car.bind()], keys=tela.llaves(ctx), meas=_meas(ctx, GREBAS_MEAS, GREBAS_MEAS_M), mats=placas_mats(),
                  wrap=lambda: ajuste(ctx), needs=("rodillera",))]


def yelmo(ctx):
    """The open helm: bowl with its comb, neck lames, cheek guards and the lifted visor. Rigid (no body shapes), 100 % Head. The hair is pressed
    under it by `armadura_casco.squash_hair` when worn (placas_caballero.Wig.helm): the rule belongs to whoever wears it, not to this piece."""
    def build(K, ctx):
        K.add(pc.made(pc.helm), {"Head": 1.0})
        K.place = lambda: np.array(K.v)         # rigid: the source's head slot
    return _pieza(ctx, "yelmo", build, ["helm"], meas=_meas(ctx, YELMO_MEAS, YELMO_MEAS_M), keys=False, pelo="armadura_casco.squash_hair")


# ---------------------------------------------------------------- limits the pieces declare (calibrated: see TALLER.md 7d)
# Each piece is held to what its own dense build measures (the max over abajo, paso, sentada, guardia, b100) + ~20 %: the library pieces keep the
# source's full mesh, so their counts are 2.5-3x the approved kit's lightened ones (the kit's per-object numbers are medidas.LIMITES_OBJETO).
# Values in the comments: the measure on the woman -> the limit. What the plate's design leaves in the body is the source's, not a library fault:
# the backplate and plackart sit 21-25 mm into the VRoid back (the same 21.4 the approved kit measures), the tassets' seated Sit_ key leaves the hip
# lames in the seat (the approved kit: 71.9 mm), the pauldron caps stand off the shoulder (GAP p90 46) by design.
# The peto is the one metal piece meant for the bust: rule 20.10 (ESTIRA <= 32 % / 10 deg at bust 40) holds at bust 35 where it copies the bust (measured 23.4 % / 5.8 deg);
# past it the variants take over, and at b100 the plate follows the key to 65 % (the approved lightened kit with mail: 124 %), held only by the family limit.
PETO_MEAS = {"PEN_N": 280, "PEN_MM": 30.0, "GAP_MAX_MM": 42.0, "GAP_P90_MM": 15.0,          # 235 / 24.9 / 34.8 / 12.7
             "ESTIRA_P90": (32.0, ("b35",)), "ESTIRA_P95": (10.0, ("b35",))}
PETO_MEAS_M = {"PEN_N": 1650, "PEN_MM": 30.0}                                                # his pesada (b100) bulges the arms and neck into the straps and gorget: 1398 / 24.9
HOMBRERAS_MEAS = {"PEN_N": 55, "PEN_MM": 6.5, "GAP_MAX_MM": 76.0, "GAP_P90_MM": 55.0}        # 43 / 5.3 / 62.6 / 45.9
HOMBRERAS_MEAS_M = {}                                                                         # 17 / 6.2 / 62.3 / 45.6: under hers
CODERA_MEAS = {"PEN_N": 335, "PEN_MM": 33.0, "GAP_MAX_MM": 40.0, "GAP_P90_MM": 17.0}         # 278 / 27.0 / 32.8 / 14.3
CODERA_MEAS_M = {"PEN_N": 1260, "PEN_MM": 84.0, "GAP_MAX_MM": 45.0, "GAP_P90_MM": 21.0}      # his pesada arm bulges 70 mm into the cop at guardia b100 (1070 / 69.7 / 37.9 / 18.0; b0 under hers)
BRAZAL_MEAS = {"PEN_N": 10, "PEN_MM": 2.5, "GAP_MAX_MM": 19.0, "GAP_P90_MM": 14.0}           # 0 / 0 / 15.8 / 11.2 (a closed forearm, nothing in the body: a small tolerance)
BRAZAL_MEAS_M = {}                                                                            # 0 / 0 / 15.8 / 11.7
GUANTELETE_MEAS = {"PEN_N": 520, "PEN_MM": 13.0, "GAP_MAX_MM": 14.0, "GAP_P90_MM": 9.0}      # 434 / 10.6 / 11.5 / 7.6 (the finger plates in the hand's own mesh)
GUANTELETE_MEAS_M = {"PEN_MM": 14.5}                                                          # 460 / 12.2 / 12.2 / 7.8
FALDAR_MEAS = {"PEN_N": 3150, "PEN_MM": 94.0, "GAP_MAX_MM": 94.0, "GAP_P90_MM": 48.0}        # 2630 / 77.9 / 77.9 / 39.7: seated (see above), abajo / paso / guardia under 25
FALDAR_MEAS_M = {"PEN_N": 2800, "PEN_MM": 96.0, "GAP_MAX_MM": 106.0, "GAP_P90_MM": 53.0, "CERCA_N": 1}   # 2341 / 79.8 / 88.5 / 44.4 and one 4.7 mm island at b100
RODILLERA_MEAS = {"PEN_N": 82, "PEN_MM": 13.6, "GAP_MAX_MM": 62.0, "GAP_P90_MM": 18.5}        # 68 / 11.3 / 51.4 / 15.3 (seated: the cop and cuisse on the bent thigh)
RODILLERA_MEAS_M = {"PEN_N": 220, "PEN_MM": 21.5, "GAP_MAX_MM": 65.0, "GAP_P90_MM": 19.5}    # 182 (b100) / 17.9 / 54.0 / 16.4
GREBAS_MEAS = {"PEN_N": 10, "PEN_MM": 2.5, "GAP_MAX_MM": 36.0, "GAP_P90_MM": 12.0}           # 0 / 0 / 29.6 / 9.6 (the toe cap stands off the sole's rocker)
GREBAS_MEAS_M = {"GAP_MAX_MM": 39.0}                                                          # 32.2
YELMO_MEAS = {"PEN_N": 64, "PEN_MM": 6.0, "GAP_MAX_MM": 80.0, "GAP_P90_MM": 48.0}            # 53 / 4.9 / 66.4 / 40.1 (an open helm: the bowl is far from the face)
YELMO_MEAS_M = {}                                                                             # 24 / 3.9 / 66.6 / 39.8

PIEZAS = {"peto": peto, "hombreras": hombreras, "codera": codera, "brazal": brazal, "guantelete": guantelete, "faldar": faldar,
          "rodillera": rodillera, "grebas": grebas, "yelmo": yelmo}
FAMILIAS = {"placas": tuple(PIEZAS)}
