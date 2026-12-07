"""Render one 256x256 transparent item icon per item id, and stage the FBX models.

    blender -b --factory-startup -P iconos_render.py -- <out_dir> [id ...]

<out_dir> receives Juego/Assets/Resources/Iconos/<id>.png (rendered) and
Juego/Assets/Resources/Modelos/<name>.fbx (new models exported, existing ones
copied from Juego/Assets/Models). Models are built in-process from the same
generator scripts, so colours match the FBX exactly.
"""
import importlib
import math
import os
import shutil
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import comun  # noqa: E402

ROOT = os.path.dirname(os.path.dirname(DIR))
GROUPS = ["recursos_comida", "recursos_materiales", "recursos_monstruo", "objetos", "recursos_extra"]

# item id -> model name (default: same name). Item ids come from Narrativa.json "Resources"
# plus the Core constants; the extra potion ids are for the mana / vigor potions.
ID_TO_MODEL = {
    "madera_roble": "tablones_roble", "piedra": "bloque_piedra", "pocion_menor": "pocion",
    "gel_slime": None, "piel_lobo": None, "colmillo_curvo": None, "colmillo_ogro": None,
    "mineral_cobre": None, "mineral_hierro": None, "carbon": None, "hierbas": None,
    "hierba_cienaga": None, "hueso_antiguo": None, "lingote_hierro": None, "pan": None,
    "trigo": None, "lingote_cobre": None, "antidoto": None, "cantimplora": None,
    "cantimplora_llena": None, "libro_cocinero": None, "mochila_grande": None,
    "oreja_goblin": None, "esporas": None, "insignia_clan": None, "seda_arana": None,
    "escama_pantano": None, "escama_guiverno": None, "mercancia_robada": None,
    "esquirla_gargola": None, "corazon_piedra": None, "lingote_viejo": None,
    "acero_maldito": None, "cuerno_demonio": None, "ala_murcielago": None,
    "chispa_fatua": None, "flor_lunar": None, "velo_espectral": None,
    "garra_necrofago": None, "esencia_sombra": None, "pocion_mana": None, "pocion_vigor": None,
    "cana_pescar": None, "lombrices": None,
}
ICON_TILT = {"cana_pescar": (math.radians(62), 0.0, math.radians(-52))}
EMISSIVE = {"chispa": 2.0, "violeta_brillo": 2.5, "brasa": 2.5, "rubi": 1.2, "luna_petalo": 0.25, "velo": 0.35}


def builders():
    out = {}
    for g in GROUPS:
        mod = importlib.import_module(g)
        for name, fn in mod.MODELS.items():
            out[name] = (mod.FOLDER, fn)
    return out


def setup_scene(res):
    sc = bpy.context.scene
    for eng in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            sc.render.engine = eng
            break
        except TypeError:
            pass
    sc.render.resolution_x = sc.render.resolution_y = res
    sc.render.film_transparent = True
    sc.render.image_settings.file_format = "PNG"
    sc.render.image_settings.color_mode = "RGBA"
    sc.render.filter_size = 1.0
    for vt in ("Standard", "AgX"):
        try:
            sc.view_settings.view_transform = vt
            break
        except TypeError:
            pass
    sc.world = bpy.data.worlds.new("mundo")
    sc.world.use_nodes = True
    bg = next(n for n in sc.world.node_tree.nodes if n.type == "BACKGROUND")
    bg.inputs["Color"].default_value = (0.75, 0.78, 0.85, 1)
    bg.inputs["Strength"].default_value = 0.55
    cam = bpy.data.objects.new("cam", bpy.data.cameras.new("cam"))
    cam.data.type = "ORTHO"
    sc.collection.objects.link(cam)
    sc.camera = cam
    # key (warm, upper left front), fill (soft), rim (cool, behind right)
    for name, loc, energy, col, size in (
            ("key", (-1.6, -1.8, 2.2), 260, (1.0, 0.95, 0.88), 2.5),
            ("fill", (2.2, -1.5, 0.8), 70, (0.85, 0.92, 1.0), 3.0),
            ("rim", (1.5, 2.2, 1.6), 200, (0.75, 0.85, 1.0), 1.5)):
        ld = bpy.data.lights.new(name, "AREA")
        ld.energy, ld.size, ld.color = energy, size, col
        lo = bpy.data.objects.new(name, ld)
        lo.location = loc
        sc.collection.objects.link(lo)
        d = Vector((0, 0, 0.1)) - Vector(loc)
        lo.rotation_euler = d.to_track_quat("-Z", "Y").to_euler()
    return cam


def make_emissive(obj):
    for mat in obj.data.materials:
        k = EMISSIVE.get(mat.name)
        if not k:
            continue
        bsdf = next(n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        bsdf.inputs["Emission Color"].default_value = bsdf.inputs["Base Color"].default_value
        bsdf.inputs["Emission Strength"].default_value = k


def frame(cam, obj, fill=0.8):
    """Three-quarter view; centre the object's projected box and fit it to `fill` of the frame."""
    el, az = math.radians(28), math.radians(-38)
    d = Vector((math.sin(-az) * math.cos(el), -math.cos(az) * math.cos(el), math.sin(el)))
    rot = (-d).to_track_quat("-Z", "Y")
    right, up = rot @ Vector((1, 0, 0)), rot @ Vector((0, 1, 0))
    corners = [obj.matrix_world @ v.co for v in obj.data.vertices]
    xs = [c.dot(right) for c in corners]
    ys = [c.dot(up) for c in corners]
    w, h = max(xs) - min(xs), max(ys) - min(ys)
    center = right * (max(xs) + min(xs)) / 2 + up * (max(ys) + min(ys)) / 2  # depth irrelevant for ortho
    cam.rotation_euler = rot.to_euler()
    cam.location = center + d * 5
    cam.data.ortho_scale = max(w, h) / fill
    cam.data.clip_end = 50


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out = argv[0]
    only = set(argv[1:])
    icons = os.path.join(out, "Juego", "Assets", "Resources", "Iconos")
    models = os.path.join(out, "Juego", "Assets", "Resources", "Modelos")
    os.makedirs(icons, exist_ok=True)
    os.makedirs(models, exist_ok=True)
    build = builders()
    existing = {os.path.splitext(f)[0]: os.path.join(ROOT, "Juego", "Assets", "Models", sub, f)
                for sub in ("Objetos", "Recursos")
                for f in os.listdir(os.path.join(ROOT, "Juego", "Assets", "Models", sub)) if f.endswith(".fbx")}
    rows = []
    for item_id, model in ID_TO_MODEL.items():
        if only and item_id not in only:
            continue
        model = model or item_id
        folder, fn = build[model]
        comun.reset_scene()
        cam = setup_scene(256)
        obj = fn()
        bpy.context.view_layer.update()
        if model in existing:
            if not os.path.exists(os.path.join(models, model + ".fbx")):
                shutil.copy(existing[model], os.path.join(models, model + ".fbx"))
        else:
            comun.export_fbx(obj, os.path.join(models, model + ".fbx"))
        if item_id in ICON_TILT:  # a long thin thing reads better lying across the icon (the FBX stays upright)
            obj.rotation_euler = ICON_TILT[item_id]
            bpy.context.view_layer.update()
        make_emissive(obj)
        frame(cam, obj)
        bpy.context.scene.render.filepath = os.path.join(icons, item_id + ".png")
        bpy.ops.render.render(write_still=True)
        rows.append((item_id, model, model in existing))
    # remaining existing models with no item id (crate, barrel...) are copied too
    for name, path in existing.items():
        dst = os.path.join(models, name + ".fbx")
        if not os.path.exists(dst):
            shutil.copy(path, dst)
    for r in rows:
        print("ICON", *r)


if __name__ == "__main__":
    main()
