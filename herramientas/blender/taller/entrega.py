"""Delivery of a composed set (TALLER.md 7f): the review light and tiles, the FBX export of each piece, the sheets out of the tiles.

    luz()                                         the review HDRI and exposure the gallery sheets use
    toma(ctx, path, rz, pivot, ortho, px, ...)    one review tile of the dressed character (ap.tile): pose, bust bar, yaw, height fraction
    exportar(blend, objeto, nombre, ...)          open the saved kit, keep one piece, export + verify the FBX, copy it to the game's folder
    tablero(filas, ruta, ...)                     tiles into one sheet with Pillow, optional Spanish labels (system Python, no Blender needed)
Numbers are the sets' (finalize_piece / shots / export of peregrino_sanador): nothing changed.
"""
import os
import sys

DIR = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))      # herramientas/blender
sys.path.insert(0, DIR)

EXPOSURE = -0.62                    # review exposure of every gallery sheet
TILE_BASE_PX = 420                  # the tile size ap.tile renders at 100 %
GAME = os.environ.get("GAME_OUT") or os.path.normpath(os.path.join(DIR, "..", "..", "Juego", "Assets", "Resources", "Armaduras"))
BG = (196, 199, 205)                # sheet background (personajes_galeria.BG)
LABEL_H = 30                        # px under a tile for its Spanish line


def luz():
    import armadura_peto_placas as pp
    import bpy
    pp.review_light()
    bpy.context.scene.view_settings.exposure = EXPOSURE


def toma(ctx, path, rz, pivot, ortho, px, pose="abajo", b=0, altura=1.80):
    """pivot and ortho are fractions of the character's height (the woman's tables use 1.70)."""
    import armadura_pesada as ap
    import bpy
    ctx.set_pose(pose, b)
    bpy.context.scene.render.resolution_percentage = round(px / TILE_BASE_PX * 100)
    ap.tile(ctx.rig, rz, "", path, pivot * altura, ortho * altura)


def plain(name):
    return name.split(".", 1)[0]


def exportar(blend, objeto, nombre, prefijo, game=GAME, out=None):
    """Export one piece of a saved kit: renamed `nombre`, unused material slots dropped, the skin keys back at 0, the materials renamed
    like the woman's (names must start with `prefijo`: Unity assigns by name), FBX written, verified and copied to `game`."""
    import armadura_pesada as ap
    import bpy
    import gotica_casco as gc
    import shutil
    bpy.ops.wm.open_mainfile(filepath=blend)
    ob = bpy.data.objects[objeto]
    ob.name = nombre
    rig = ob.find_armature()
    for o in [o for o in bpy.data.objects if o.type == "MESH" and o != ob]:
        bpy.data.objects.remove(o)
    me = ob.data
    me.name = nombre
    used = {q.material_index for q in me.polygons}
    for i in reversed(range(len(me.materials))):
        if i not in used:
            me.materials.pop(index=i)
    names = [plain(m.name) for m in me.materials]
    assert len(set(names)) == len(names) and all(n.startswith(prefijo) for n in names), names
    for m in bpy.data.materials:
        m.name = "vieja_" + m.name
    for i, n in enumerate(names):
        me.materials[i] = bpy.data.materials.new(n)
    if me.shape_keys:
        me.vertices.foreach_set("co", [c for kb in me.shape_keys.reference_key.data for c in kb.co])
        for kb in me.shape_keys.key_blocks:
            kb.value = 0.0
    me.update()
    me.calc_loop_triangles()
    tris, nkeys = len(me.loop_triangles), (len(me.shape_keys.key_blocks) - 1 if me.shape_keys else 0)
    print("EXPORTADO %s: %d triangulos, %d vertices, %d claves, %s" % (nombre, tris, len(me.vertices), nkeys, names))
    fbx = os.path.join(out or ap.OUT, nombre + ".fbx")
    gc.export(rig, [ob], fbx)
    ap.verify(fbx, [nombre])
    o2 = bpy.data.objects[nombre]
    o2.data.calc_loop_triangles()
    assert len(o2.data.loop_triangles) == tris, (nombre, len(o2.data.loop_triangles), tris)
    assert (len(o2.data.shape_keys.key_blocks) - 1 if o2.data.shape_keys else 0) == nkeys, nombre
    os.makedirs(game, exist_ok=True)
    shutil.copyfile(fbx, os.path.join(game, nombre + ".fbx"))
    return fbx, tris


def tablero(filas, ruta, w, h, etiquetas=None, recorte=None):
    """filas: [[tile path or None]]; each cell cropped to the w x h (cover) and, with `etiquetas` (same shape), a line of text at its foot."""
    from PIL import Image, ImageDraw, ImageFont
    try:
        font = ImageFont.truetype("arial.ttf", 22)
    except OSError:
        font = ImageFont.load_default()
    B = Image.new("RGB", (max(len(r) for r in filas) * w, len(filas) * h), BG)
    d = ImageDraw.Draw(B)
    for j, fila in enumerate(filas):
        for i, src in enumerate(fila):
            if src:
                im = Image.open(src).convert("RGB")
                k = max(w / im.width, h / im.height)
                im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
                x, y = (im.width - w) // 2, (im.height - h) // 2
                B.paste(im.crop((x, y, x + w, y + h)), (i * w, j * h))
    for j in range(len(filas)):                 # labels last: a long line runs over the next cell
        for i in range(len(filas[j])):
            if etiquetas and etiquetas[j][i]:
                d.text((i * w + 8, j * h + h - LABEL_H), etiquetas[j][i], fill=(25, 25, 30), font=font)
    os.makedirs(os.path.dirname(ruta), exist_ok=True)
    B.save(ruta)
    print("HOJA", ruta, B.size)
    return B
