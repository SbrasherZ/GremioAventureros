"""Review sheets for the VRoid human bases (run personajes_vroid.py first).

    blender --background --factory-startup --python personajes_vroid_galeria.py [-- sheet ...]

Sheets in docs/galeria/personajes/ (prefix vroid_base_): vistas, claves_cuerpo
(one per sex), claves_cara, combinaciones, expresiones. Scene, tile render and
stitching come from personajes_galeria.py; here the textures get a share of
emission so the anime colours read as painted.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

TILES = os.path.join(pv.OUT, "_tiles_vroid")
SHEETS = ["vistas", "claves_cuerpo", "claves_cara", "combinaciones", "expresiones", "busto"]
BUST_ROWS = [("busto 0", {}), ("busto 50", {"Bust_Big": 0.5}), ("busto 100", {"Bust_Big": 1}),
             ("100 + sosten", {"Bust_Big": 1, "Bust_Lift": 1}), ("0 + sosten", {"Bust_Lift": 1})]
BUST_VIEWS = [(0, "frente"), (-45, "3/4"), (-90, "perfil")]
EMIT = 0.25        # texture colour added as emission
SUN = 1.4           # key light energy (pg default is brighter, for untextured bodies)
SIDE_KEYS = ("Belly", "Glutes", "Bust", "Chest")      # read better from the side
COMBOS = [   # (label, root bone scale, keys)
    ("alto delgado", 1.06, {"Weight_Thin": 1, "Arms_Thin": 0.5, "Thighs_Thin": 0.5, "Waist_Narrow": 0.5}),
    ("bajo robusto", 0.92, {"Weight_Heavy": 1, "Belly_Big": 0.7, "Waist_Wide": 0.7, "Face_Round": 1,
                            "Jaw_Wide": 0.5}),
    ("curvas", 1.0, {"Hips_Wide": 1, "Glutes_Big": 1, "Thighs_Thick": 0.7, "Waist_Narrow": 1,
                     "Bust_Big": 1, "Chest_Big": 0.5}),
    ("musculoso", 1.02, {"Muscle_High": 1, "Shoulders_Wide": 1, "Chest_Big": 1, "Arms_Thick": 0.6,
                         "Waist_Narrow": 0.5, "Jaw_Wide": 0.5}),
]
EXPRESSIONS = ["Blink", "Joy", "Angry", "A"]


def open_sex(sex):
    body, rig = pg.open_sex(sex)
    for m in body.data.materials:
        nt = m.node_tree
        tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE")
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        nt.links.new(tex.outputs["Color"], bsdf.inputs["Emission Color"])
        bsdf.inputs["Emission Strength"].default_value = EMIT
    bpy.data.objects["sol"].data.energy = SUN
    return body, rig


def tiles_for(sex, title, sheets):
    body, rig = open_sex(sex)
    H = pv.SEXES[sex]["height"]
    names = [k.name for k in body.data.shape_keys.key_blocks]
    out = {}

    def t(name, values, rz, kind, text, scale=1.0):
        pg.set_keys(body, values)
        root = rig.pose.bones["Root"]
        root.scale = (scale,) * 3
        bpy.context.view_layer.update()
        snap = pg.snapshot(body, "snap")
        if kind == "body":
            args = (Vector((0, 0, 0.52 * H)), rz, 2.0 * H / 1.7 * 1.08, (380, 380))
        elif kind == "chest":
            args = (Vector((0, 0, 0.71 * H)), rz, 0.50 * H / 1.7, (340, 340))
        else:
            args = (Vector((0, 0, 0.895 * H)), rz, 0.30 * H / 1.7, (320, 320))
        p = pg.render_tile(snap, *args, text, os.path.join(TILES, "%s_%s.png" % (sex, name)))
        bpy.data.objects.remove(snap)
        root.scale = (1, 1, 1)
        return p

    if "vistas" in sheets:
        out["vistas"] = [t("v%d" % i, {}, rz, "body", "%s %s" % (title, lab))
                         for i, (rz, lab) in enumerate([(0, "frente"), (-90, "lado"), (180, "espalda")])]
    if "claves_cuerpo" in sheets:
        body_keys = [k for k in list(pv.KEYS_BODY) + list(pv.KEYS_SEX[sex]) if k in names]
        tiles = [t("kb_base", {}, 0, "body", "base frente"), t("kb_base_l", {}, -90, "body", "base lado"),
                 t("kb_base_e", {}, 180, "body", "base espalda")]
        for k in body_keys:
            side = k.startswith(SIDE_KEYS)
            tiles.append(t("kb_" + k, {k: 1}, -90 if side else 0, "body", k))
        n = 7 if len(tiles) % 7 == 0 else 5      # full rows (stitch pads in linear colour)
        out["claves_cuerpo"] = [tiles[i:i + n] for i in range(0, len(tiles), n)]
    if "claves_cara" in sheets:
        out["claves_cara"] = ([t("kc_base", {}, 0, "head", "%s base" % title),
                               t("kc_base_l", {}, -60, "head", "base 3/4")]
                              + [t("kc_" + k, {k: 1}, -60 if k in ("Chin_Long", "Nose_Big", "Nose_Small") else 0,
                                   "head", k) for k in pv.KEYS_FACE])
    if "combinaciones" in sheets:
        out["combinaciones"] = [t("cb_base", {}, -25, "body", "%s base" % title)] + [
            t("cb%d" % i, {k: v for k, v in keys.items() if k in names}, -25, "body", lab, scale)
            for i, (lab, scale, keys) in enumerate(COMBOS)]
    if "expresiones" in sheets:
        out["expresiones"] = [t("ex_base", {}, 0, "head", "%s neutra" % title)] + [
            t("ex_" + k, {k: 1}, 0, "head", k) for k in EXPRESSIONS]
    if "busto" in sheets and sex == "f":     # the bust keys with the arms down (Bust_Small is unchanged)
        pg.pose_arms_down(rig, 1)
        out["busto"] = [[t("bu%d_%d" % (i, j), keys, rz, "chest", "%s %s" % (lab, view))
                         for j, (rz, view) in enumerate(BUST_VIEWS)] for i, (lab, keys) in enumerate(BUST_ROWS)]
        pg.reset_pose(rig)
    return out


def main():
    sheets = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else SHEETS
    os.makedirs(TILES, exist_ok=True)
    per = {sex: tiles_for(sex, title, sheets) for sex, title in pg.SEXES if sheets != ["busto"] or sex == "f"}
    gal = lambda n: os.path.join(pg.GAL, "vroid_base_%s.png" % n)  # noqa: E731
    for name in ("vistas", "claves_cara", "combinaciones", "expresiones"):
        if name in sheets:
            pg.stitch([per[s][name] for s, _ in pg.SEXES], gal(name))
    if "claves_cuerpo" in sheets:
        for s, _ in pg.SEXES:
            pg.stitch(per[s]["claves_cuerpo"], gal("claves_cuerpo_" + s))
    if "busto" in sheets:
        pg.stitch(per["f"]["busto"], gal("busto_f"))


if __name__ == "__main__":
    main()
