"""Bench context: body, rig, Skin, cl.Ctx, hip hang_map, the one pose table and the bust chain.

    ctx = Ctx("f", kit="salida/Armaduras/custodia_f.blend")     # a built kit: rig, body and pieces skinned
    ctx = Ctx("m")                                              # the bare body
    ctx.set_pose("sentada", 100)                                # keys, pose, heel, Sit/Knee keys as Unity drives them

Skin, cl.Ctx and the hang_map are cached in salida/taller/cache_<sex>.npz, keyed on the humano_<sex>.blend mtime.
"""
import json
import os
import sys
import types

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_brazos as ab  # noqa: E402
import banador_f as bf  # noqa: E402
import cuero_juegos as cj  # noqa: E402
import cuero_ligero as cl  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import guerrero_oso as gu  # noqa: E402
import personajes_galeria as pg  # noqa: E402

CACHE_DIR = os.path.join(DIR, "salida", "taller")
TACON = os.path.join(DIR, "salida", "Armaduras", "tacon_f.json")
HANG = dict(top=0.961, bottom=0.45)             # m: the hip hang_map from the skirt top (custodia SKIRT_TOP) to the knee (the woman's)
CROTCH_F = 0.8655324                                # m: the woman's crotch height; heights of the library are hers, `ctx.dz` lifts them to the man
HEAVY = {"Weight_Heavy": 1.0, "Muscle_High": 1.0}   # the man's two extreme keys (TALLER 2): `pesada` was both at once
# author 2026-12-07: the two read as one fat-and-wide body; they are tested apart now: the man's bar 70 is the fat one, 100 the muscular one
EXTREMOS_M = {70: {"Weight_Heavy": 1.0}, 100: {"Muscle_High": 1.0}}
SKIN_ARRAYS = ("T", "P0", "used", "Wb", "wleg", "warm", "E")


def poses(sex):
    """The single pose table: name -> fn(rig, k). Female: gu.poses (heel and Sit keys are added by set_pose)."""
    if sex == "f":
        return gu.poses()
    out = dict(cl.poses("m"))
    out["sentada"] = out.pop("sentado")
    out.update(arriba=pg.pose_overhead, correr=gu.pose_run, adelante=ab.pose_forward)
    return out


def _top(C):
    return HANG["top"] + C.M["crotch"] - CROTCH_F


def _build(body, rig, sex):
    skin = bf.Skin(body)
    C = cl.Ctx(skin, rig, sex)
    # hang_map wants a layer `under` the sheet: on the bare body it is an empty one
    none = types.SimpleNamespace(cl=types.SimpleNamespace(T=np.zeros((0, 3), int)), base=[np.zeros((0, 3))])
    return skin, C, cj.hang_map(C, skin, _top(C), HANG["bottom"] + C.M["crotch"] - CROTCH_F, none)


def _save(path, mtime, skin, C, hm):
    os.makedirs(CACHE_DIR, exist_ok=True)
    d = {"mtime": mtime, "groups": np.array(skin.groups), "M": np.array(list(C.M.values())),
         "Mk": np.array(list(C.M)), "Bk": np.array(list(C.B)), "B": np.array(list(C.B.values())),
         "sz": C.sz, "sy": C.sy, "hm_ax": hm[0], "hm_zs": hm[1], "hm_ts": hm[2], "hm_R": hm[3]}
    d.update({"skin_" + k: getattr(skin, k) for k in SKIN_ARRAYS})
    np.savez(path, **d)


def _load(path, sex, nverts, mtime):
    z = np.load(path)
    if int(z["mtime"]) != mtime:
        return None
    skin = object.__new__(bf.Skin)
    for k in SKIN_ARRAYS:
        setattr(skin, k, z["skin_" + k])
    skin.groups = [str(g) for g in z["groups"]]
    if len(skin.P0) != nverts:
        return None
    C = object.__new__(cl.Ctx)
    C.M = {str(k): float(v) for k, v in zip(z["Mk"], z["M"])}
    C.B = {str(k): v for k, v in zip(z["Bk"], z["B"])}
    C.sex, C.sz, C.sy = sex, z["sz"], z["sy"]
    if abs(float(z["hm_zs"][0]) - _top(C)) > 1e-4:      # a map built before the heights followed the body
        return None
    return skin, C, (z["hm_ax"], z["hm_zs"], z["hm_ts"], z["hm_R"])


class Ctx:
    def __init__(self, sex="f", kit=None):
        src = os.path.join(pg.pj.OUT, "humano_%s.blend" % sex)
        cache, mtime = os.path.join(CACHE_DIR, "cache_%s.npz" % sex), os.stat(src).st_mtime_ns
        if kit:
            bpy.ops.wm.open_mainfile(filepath=os.path.abspath(kit))
            self.body, self.rig = bpy.data.objects["humano_" + sex], bpy.data.objects["humano_%s_rig" % sex]
        else:
            self.body, self.rig = pg.open_sex(sex)
            if sex == "f":
                cj.game_keys(self.body)
        self.sex, self.fem, self.kit = sex, sex == "f", kit
        self.pieces = [o for o in bpy.data.objects if o.type == "MESH" and o is not self.body
                       and o.find_armature() is self.rig]
        got = _load(cache, sex, len(self.body.data.vertices), mtime) if os.path.exists(cache) else None
        self.cache_hit = got is not None
        self.skin, self.C, self.hm = got or _build(self.body, self.rig, sex)
        if not got:
            _save(cache, mtime, self.skin, self.C, self.hm)
        self.poses = poses(sex)
        self.lift = json.load(open(TACON))["hip_lift_m"] if self.fem else 0.0
        self.dz = 0.0 if self.fem else self.C.M["crotch"] - CROTCH_F      # the library's heights are the woman's: for her exactly 0 (a 2e-9 residue flips cuts that sit on a skin row)

    def bust(self, b):
        """Shape-key values of the bust bar b (0, 35, 70, 100); the man's 100 is `pesada`."""
        return (cl.BAR[b] if b in cl.BAR else {}) if self.fem else {**{k: 0.0 for k in HEAVY}, **EXTREMOS_M.get(b, {})}     # the man's other bars set both back to 0: {} left the last tile's keys on

    def set_pose(self, name, b=0):
        """Bust keys, then pose, heel (women), Sit_/Knee_ keys driven by the thigh and `Sentada` (what Unity does)."""
        self.pose = name
        obs = [self.body] + self.pieces
        cl.set_keys(obs, self.bust(b))
        pg.reset_pose(self.rig)
        self.poses[name](self.rig, 1.0)
        if self.fem:
            fl.LIFT[0] = self.lift
            fl.heel(self.rig)
        fl.drive_sit_keys(self.rig, self.pieces)
        for o in self.pieces:
            if o.data.shape_keys and "Sentada" in o.data.shape_keys.key_blocks:
                o.data.shape_keys.key_blocks["Sentada"].value = float(name == "sentada")
        bpy.context.view_layer.update()
