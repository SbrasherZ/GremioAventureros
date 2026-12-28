"""Close review shots of civil clothes as Unity shows them (backs culled), any poses, bust bars and creator keys.

    blender --background --factory-startup --python ropa_civil_hojas.py -- sx=f piezas=uniforme_arriba_f,uniforme_falda_f
        out=<folder> tomas=cuello,axila,... [de=<folder of the .blend files>] [res=700]

A shot (SHOTS) is: height the camera looks at, metres across, degrees the figure turns, pose, bust bar, creator keys[, x].
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_peto as fp  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402


def down(r, k):
    fp.arms_down(r, k)


def front(r, k):
    """Both arms straight forward."""
    for s in (1, -1):
        pg.side(r, s, "UpperArm", (0, 0, 1), -80)
        pg.side(r, s, "UpperArm", (1, 0, 0), 0)


def fist(r, k):
    """Arms forward, every finger closed."""
    front(r, k)
    for s in (1, -1):
        for f in ("Index", "Middle", "Ring", "Little"):
            for b in ("Proximal", "Intermediate", "Distal"):
                pg.side(r, s, f + b, (0, 1, 0), 75)


T = lambda r, k: None  # noqa: E731
POSES = {"T": T, "abajo": down, "paso": al.pose_walk, "guardia": fb.pose_guard, "adelante": front, "punos": fist, "sentada": fl.pose_sit}
HEAVY, THIN = {"Weight_Heavy": 1.0}, {"Weight_Thin": 1.0}
MIX = {"Weight_Heavy": 0.6, "Hips_Wide": 0.7, "Shoulders_Wide": 0.6}
SHOTS = {
    "entera": (0.86, 1.85, 0, "abajo", 35, {}), "entera34": (0.86, 1.85, -35, "abajo", 55, {}),
    "entera_e": (0.86, 1.85, 180, "abajo", 35, {}), "entera_p": (0.86, 1.85, -90, "paso", 35, {}),
    "torso": (1.18, 0.62, 0, "abajo", 35, {}), "torso34": (1.18, 0.62, -35, "abajo", 75, {}),
    "torso100": (1.18, 0.62, -35, "abajo", 100, {}), "perfil": (1.18, 0.62, -90, "abajo", 55, {}),
    "perfil100": (1.18, 0.62, -90, "abajo", 100, {}), "espalda": (1.18, 0.62, 180, "abajo", 35, {}),
    "cuello": (1.36, 0.24, 0, "abajo", 35, {}), "cuello34": (1.36, 0.24, -40, "abajo", 55, {}),
    "cuello_e": (1.36, 0.30, 160, "abajo", 35, {}),
    "tablas": (0.86, 0.26, 0, "abajo", 35, {}), "tablas34": (0.86, 0.30, -50, "abajo", 35, {}),
    "mono": (1.335, 0.13, 0, "abajo", 35, {}), "hombro": (1.39, 0.12, -30, "abajo", 35, {}, -0.02),
    "axila_z": (1.29, 0.14, -70, "adelante", 75, {}, 0.02), "axila_c": (1.29, 0.12, -40, "abajo", 55, {}, 0.08),
    "axila": (1.24, 0.28, -70, "abajo", 55, {}), "axila_t": (1.26, 0.36, -30, "T", 55, {}, -0.14),
    "flaco": (1.15, 1.0, -30, "abajo", 0, THIN), "musculo": (1.15, 1.0, -30, "abajo", 0, {"Muscle_High": 1.0, "Arms_Thick": 1.0}), "axila_g": (1.26, 0.40, -50, "guardia", 55, {}), "axila_a": (1.26, 0.40, -70, "adelante", 75, {}),
    "puno": (1.20, 0.26, -25, "abajo", 35, {}, -0.17), "ruedo": (1.02, 0.34, -30, "abajo", 35, {}),
    "bajo_busto": (1.14, 0.34, -30, "abajo", 75, {}),
    "pesada": (1.18, 0.70, -30, "abajo", 35, HEAVY), "flaca": (1.18, 0.62, -30, "abajo", 35, THIN),
    "mezcla": (1.18, 0.70, -30, "abajo", 55, MIX), "pesada_e": (1.18, 0.70, 150, "abajo", 35, HEAVY),
    "guardia": (1.18, 0.75, -35, "guardia", 55, {}), "adelante": (1.18, 0.75, -35, "adelante", 55, {}),
    "sentada": (0.95, 1.2, -40, "sentada", 55, {}), "paso": (0.86, 1.85, -35, "paso", 55, {}),
    "piernas": (0.62, 1.0, 0, "abajo", 35, {}), "piernas34": (0.62, 1.0, -40, "paso", 35, {}),
    "piernas_e": (0.62, 1.0, 180, "abajo", 35, {}), "piernas_s": (0.62, 1.0, -40, "sentada", 35, {}),
    "falda": (0.90, 0.45, -20, "abajo", 35, {}), "falda_e": (0.90, 0.45, 160, "abajo", 35, {}),
    "pie_i": (0.05, 0.24, 100, "paso", 35, {}, 0.0), "pie_l": (0.05, 0.30, -90, "T", 35, {}), "pie_a": (0.05, 0.30, 60, "T", 35, {}),
    "puno_e": (0.98, 0.24, 180, "abajo", 35, {}, -0.27), "paso_c": (0.95, 0.55, -35, "paso", 55, {}), "puno_c": (1.34, 0.45, -50, "punos", 35, {}, -0.35), "cuello100": (1.30, 0.40, -15, "abajo", 100, {}), "mano": (1.34, 0.30, 0, "T", 35, {}, 0.66), "mano_a": (0.88, 0.26, -30, "abajo", 35, {}, -0.24), "mano_g": (1.25, 0.60, -35, "guardia", 35, {}, -0.2),
    "flaco": (1.15, 1.0, -30, "abajo", 0, THIN), "musculo": (1.15, 1.0, -30, "abajo", 0, {"Muscle_High": 1.0, "Arms_Thick": 1.0}), "axila_g": (1.30, 0.30, 25, "guardia", 100, {}), "flaca_e": (1.0, 0.5, -150, "abajo", 35, THIN), "falda_paso": (1.0, 0.6, -140, "paso", 35, {}), "axila_h": (1.30, 0.12, -30, "abajo", 35, HEAVY, 0.10), "botas_p": (0.36, 0.5, 140, "paso", 35, {}), "botas_q": (0.30, 0.45, -60, "guardia", 35, {}), "botas_t": (0.17, 0.44, -35, "abajo", 35, THIN), "botas_h": (0.17, 0.44, -35, "abajo", 35, HEAVY), "botas": (0.17, 0.44, -35, "T", 35, {}), "botas_l": (0.17, 0.44, -90, "T", 35, {}), "botas_e": (0.17, 0.44, 150, "T", 35, {}), "cadera": (0.98, 0.40, -25, "abajo", 35, {}),
    "pies": (0.08, 0.36, -35, "T", 35, {}), "pies_f": (0.08, 0.36, 0, "T", 35, {}), "pies_e": (0.08, 0.36, 150, "T", 35, {}),
}


def load(rig, path, name):
    with bpy.data.libraries.load(path) as (_, dst):
        dst.objects = [name]
    ob = dst.objects[0]
    bpy.context.scene.collection.objects.link(ob)
    ob.parent = rig
    for m in ob.modifiers:
        if m.type == "ARMATURE":
            m.object = rig
    for m in ob.data.materials:
        if m:
            m.use_backface_culling = True
    return ob


def dress(sx, names, folder):
    body, rig = pg.open_sex(sx)
    if sx == "m":
        tb.use_male()
    folder = os.path.abspath(folder)
    obs = [load(rig, os.path.join(folder, n + ".blend"), n) for n in names]
    body.hide_render = False
    return body, rig, obs


def set_shape(objs, bar, keys, nipple=0.3):
    for o in objs:
        kb = o.data.shape_keys.key_blocks if o.data.shape_keys else []
        w = {}
        for s, x in (tb.BAR_AT(bar) if tb.SEX == "f" else {}).items():
            w[s] = x
            if s in tb.pv.NIPPLE_KEYS:
                w[tb.pv.NIPPLE_KEYS[s]] = x * nipple
        w.update(keys)
        for k in list(kb)[1:]:
            k.value = w.get(k.name, 0.0)
    bpy.context.view_layer.update()


def pose(rig, name):
    pg.reset_pose(rig)
    POSES[name](rig, tb.kpose())
    bpy.context.view_layer.update()


def bar_at(bar):
    """The body bar's chain weights at any value, as the game blends them: between the two nearest measured stops."""
    if bar in tb.BAR:
        return dict(tb.BAR[bar])
    ks = sorted(tb.BAR)
    lo, hi = max(k for k in ks if k < bar), min(k for k in ks if k > bar)
    f = (bar - lo) / (hi - lo)
    return {n: (1 - f) * tb.BAR[lo].get(n, 0) + f * tb.BAR[hi].get(n, 0) for n in {*tb.BAR[lo], *tb.BAR[hi]}}


tb.BAR_AT = bar_at


def shoot(body, rig, obs, names, out, res=700):
    os.makedirs(out, exist_ok=True)
    pp.review_light()
    bpy.data.objects["relleno"].data.energy *= 0.5
    bpy.context.scene.view_settings.exposure = -0.75       # white cloth burnt out and its folds were lost
    s, cam = bpy.context.scene, bpy.context.scene.camera
    s.render.resolution_x = s.render.resolution_y = res
    s.render.image_settings.file_format = "PNG"
    for n in names:
        z, w, rz, ps, bar, keys, *x = SHOTS[n]
        pose(rig, ps)
        fl.drive_sit_keys(rig, obs)
        set_shape([body] + obs, bar, keys)
        if ps == "sentada":
            fl.drive_sit_keys(rig, [o for o in obs if o.data.shape_keys and "Sit_L" in o.data.shape_keys.key_blocks])
        rig.rotation_mode = "XYZ"
        rig.rotation_euler = (0, 0, math.radians(rz))
        cam.data.ortho_scale = w * tb.ZK
        cam.location = Vector((x[0] if x else 0.0, -20, z * tb.ZK))
        cam.rotation_euler = (math.radians(90), 0, 0)
        s.render.filepath = os.path.join(out, n + ".png")
        bpy.ops.render.render(write_still=True)
        rig.rotation_euler = (0, 0, 0)


if __name__ == "__main__":
    a = dict(x.split("=", 1) for x in sys.argv[sys.argv.index("--") + 1:] if "=" in x)
    names = a["piezas"].split(",")
    b, r, obs = dress(a.get("sx", "f"), names, a.get("de", ap.OUT))
    shoot(b, r, obs, a["tomas"].split(","), a["out"], int(a.get("res", 700)))
