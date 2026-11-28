"""Turns Poly Haven plants (CC0, herramientas/blender/descargas/entorno/modelos) into light game meshes for the outdoor
errand zones (Game/Greenery.cs).

The scans are far too heavy for a forest (130 000 triangles for one sapling), so each plant is rebuilt as:
  * its wood (trunk and thick branches), decimated when needed, with the scan's own bark maps;
  * foliage cards: the leaf and twig triangles are grouped into clusters, every cluster is rendered flat and unlit from
    its own best side into an atlas, and one or two crossed quads stand where the cluster was;
  * a far billboard: two crossed quads with the whole plant rendered from two sides.

Output per plant, under descargas/entorno_staging/Juego/Assets/Resources/Terceros/Entorno/vegetacion/<name>/:
  <name>.fbx          meshes <name>_lod0_madera, <name>_lod0_hojas, <name>_lod1_madera, <name>_lod1_hojas, <name>_lod2
  <name>_hojas.png    card atlas (RGBA, straight alpha, colour bled into the transparent part)
  <name>_cartel.png   billboard atlas (two tiles side by side)
  <name>_corteza_base.jpg, <name>_corteza_nor.jpg   bark maps, only for plants with wood

Run (queue first: python herramientas/cola.py tomar blender entorno 15):
  D:\\Blender\\blender.exe --background --factory-startup --python entorno_vegetacion.py -- [name ...]
"""
import json
import math
import os
import shutil
import sys

import bpy
import numpy as np
from mathutils import Matrix, Vector

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "descargas", "entorno", "modelos")
CAVE = os.path.join(os.path.dirname(os.path.dirname(HERE)), "Juego", "Assets", "Resources", "Terceros", "Cueva", "modelos")
OUT = os.path.join(HERE, "descargas", "entorno_staging", "Juego", "Assets", "Resources", "Terceros", "Entorno", "vegetacion")
TMP = os.path.join(HERE, "descargas", "entorno", "tmp")
REPORT = os.path.join(HERE, "descargas", "entorno", "vegetacion.json")

ALPHA_GAMMA = 0.6      # thin needles survive the game's alpha cut
BLEED_STEPS = 12       # pixels of colour pushed into the transparent part, against dark fringes
CARD_PAD = 1.04
TRUNK_SIDES, TRUNK_RINGS = 10, 9
TRUNK_TOP = 0.9        # share of the height the built trunk reaches
TRUNK_BARK_METRES = 1.4  # one repeat of the bark along and around the built trunk
CROSS_MIN_DEPTH = 0.3  # a cluster this deep (against its height) gets a second, crossed quad
KMEANS_STEPS = 12
KMEANS_SAMPLE = 60000

# name -> what to take and how to rebuild it:
#   src     Poly Haven id, or "cueva:<id>" for a rock model already in Resources/Terceros/Cueva
#   nodes   substrings of the node names to take ("" = all); a scan holds several plants side by side
#   height  wanted height in metres (0: keep the scan's size times `scale`)
#   cards   foliage cards (LOD0, LOD1); wood: trunk triangles (LOD0, LOD1), with `wood_mats` naming the bark materials
#   clear   share of the height under which foliage is dropped, so the trunks do not wall off the view
#   trunk   radius in metres of a trunk built here and added to the wood: a sapling scaled up to a tree keeps a
#           twig for a trunk, and the tree has to look like something that blocks a one metre cell
#   dense   copies of the foliage, each turned and a little smaller: a sapling's crown is thin for a grown tree
#   solid   decimate the whole scan (LOD0, LOD1 triangles) instead of making cards: stumps, logs, rocks
#   upright cards stand vertical (grass, flowers); patch = (copies, metres, min scale, max scale) scatters the nodes
#           over a square to make one tuft of ground cover
def plant(src, nodes=("",), height=0.0, scale=1.0, cards=(0, 0), wood=(0, 0), clear=0.0, atlas=1024, solid=None,
          wood_mats=(), bill=False, cross=True, upright=False, patch=None, trunk=0.0, dense=1):
    return dict(src=src, nodes=nodes, height=height, scale=scale, cards=cards, wood=wood, clear=clear, atlas=atlas,
                solid=solid, wood_mats=wood_mats, bill=bill, cross=cross, upright=upright, patch=patch, trunk=trunk, dense=dense)

TREE = dict(cards=(96, 30), wood=(1200, 300), atlas=2048, bill=True)
PLANTS = {
    "abeto_a": plant("fir_sapling", ("fir_sapling_a",), 9.5, clear=0.22, wood_mats=("branches",), trunk=0.21, dense=2, **TREE),
    "abeto_b": plant("fir_sapling", ("fir_sapling_b",), 8.0, clear=0.22, wood_mats=("branches",), trunk=0.19, dense=2, **TREE),
    "pino_a": plant("pine_sapling_small", ("small_a",), 9.0, clear=0.30, wood_mats=("bark",), trunk=0.20, dense=2, **TREE),
    "pino_b": plant("pine_sapling_small", ("small_c",), 7.5, clear=0.30, wood_mats=("bark",), trunk=0.18, dense=2, **TREE),
    "arbol_a": plant("island_tree_01", ("",), 10.0, wood_mats=("island_tree_01",), **TREE),
    # island_tree_03 was tried as arbol_b and left out: its trunk lies along the ground and would cross the paths.
    "arbol_c": plant("tree_small_02", ("",), 9.0, wood_mats=("trunk",), **TREE),
    "arbol_d": plant("island_tree_02", ("",), 8.5, wood_mats=("island_tree_02",), **TREE),
    "matorral_a": plant("searsia_lucida", ("lucida_a_",), 3.2, cards=(44, 14), bill=True),
    "matorral_b": plant("searsia_burchellii", ("_medium_",), 2.6, cards=(44, 14), bill=True),
    "tronco_a": plant("dead_tree_trunk", solid=(1500, 300)),
    "tronco_b": plant("dead_tree_trunk_02", scale=0.8, solid=(2500, 400)),
    "tocon_a": plant("tree_stump_01", scale=0.6, solid=(400, 120)),
    "tocon_b": plant("tree_stump_02", scale=0.6, solid=(400, 120)),
    "ramas_secas": plant("dry_branches_medium_01", ("_a",), solid=(400, 120)),
    "roca_a": plant("cueva:rock_07", height=0.7, solid=(1200, 250)),
    "roca_b": plant("cueva:rock_09", height=0.5, solid=(1200, 250)),
    "roca_c": plant("cueva:boulder_01", height=1.2, solid=(1800, 300)),
    "arbusto_a": plant("shrub_02", ("shrub_02_a",), cards=(22, 8), bill=True),
    "arbusto_b": plant("shrub_02", ("shrub_02_c",), cards=(22, 8), bill=True),
    "arbusto_c": plant("searsia_lucida", ("lucida_d_",), 1.2, cards=(22, 8), bill=True),
    "arbusto_d": plant("searsia_lucida", ("lucida_e_",), 1.3, cards=(22, 8), bill=True),
    "mata": plant("shrub_03", ("shrub_03_a", "shrub_03_c"), cards=(8, 3), atlas=512, upright=True, patch=(5, 0.7, 0.9, 1.5)),
    "helecho_a": plant("fern_02", ("fern_02_b",), cards=(10, 4), atlas=512),
    "helecho_b": plant("fern_02", ("fern_02_a",), cards=(8, 3), atlas=512),
    "ortiga": plant("nettle_plant", ("tall_a", "tall_b", "medium_a"), cards=(8, 3), atlas=512, upright=True, patch=(6, 0.6, 2.0, 3.2)),
    "maleza": plant("weed_plant_02", ("",), cards=(8, 3), atlas=512, patch=(6, 0.8, 1.5, 2.4)),
    "diente_de_leon": plant("dandelion_01", ("_a_", "_b_", "_c_"), cards=(8, 3), atlas=512, upright=True, patch=(6, 0.8, 1.0, 1.5)),
    "flor_amarilla": plant("flower_empodium", ("",), cards=(8, 3), atlas=512, upright=True, patch=(8, 0.8, 1.0, 1.4)),
    "flor_margarita": plant("flower_ursinia", ("_a_", "_b_", "_c_"), cards=(8, 3), atlas=512, upright=True, patch=(6, 0.8, 1.0, 1.4)),
    "flor_violeta": plant("periwinkle_plant", ("_01_", "_02_", "_04_"), cards=(8, 3), atlas=512, upright=True, patch=(4, 0.7, 1.0, 1.3)),
    "pasto_a": plant("grass_medium_01", ("large_", "mid_"), cards=(10, 4), atlas=1024, upright=True, patch=(14, 1.0, 1.6, 2.6)),
    "pasto_b": plant("grass_medium_02", ("",), cards=(10, 4), atlas=1024, upright=True, patch=(12, 1.0, 1.2, 2.0)),
    "pasto_alto": plant("grass_medium_01", ("tall_",), cards=(10, 4), atlas=1024, upright=True, patch=(16, 1.0, 2.6, 3.4)),
}


# ---------------------------------------------------------------- scene and reading the scan

def reset():
    bpy.ops.wm.read_factory_settings(use_empty=True)
    scene = bpy.context.scene
    for engine in ("BLENDER_EEVEE", "BLENDER_EEVEE_NEXT"):
        try:
            scene.render.engine = engine
            break
        except TypeError:
            pass
    scene.render.film_transparent = True
    scene.render.image_settings.file_format = "PNG"
    scene.render.image_settings.color_mode = "RGBA"
    scene.view_settings.view_transform = "Standard"
    scene.display_settings.display_device = "sRGB"
    try:
        scene.eevee.taa_render_samples = 8
    except AttributeError:
        pass
    world = bpy.data.worlds.new("w")
    scene.world = world
    return scene


def base_image(mat):
    """The image wired to the Principled base colour."""
    if not mat or not mat.use_nodes:
        return None
    bsdf = next((n for n in mat.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None)
    if not bsdf:
        return None
    sock = bsdf.inputs.get("Base Color") or bsdf.inputs[0]
    node = sock.links[0].from_node if sock.links else None
    while node and node.type != "TEX_IMAGE":
        link = next((i.links[0] for i in node.inputs if i.links), None)
        node = link.from_node if link else None
    return node.image if node else None


def flat_material(name, image, alpha_path):
    """Unlit: the base colour as emission, cut by the scan's separate alpha map when it has one."""
    mat = bpy.data.materials.new(name)
    mat.use_nodes = True
    nt = mat.node_tree
    nt.nodes.clear()
    out = nt.nodes.new("ShaderNodeOutputMaterial")
    emit = nt.nodes.new("ShaderNodeEmission")
    if image:
        tex = nt.nodes.new("ShaderNodeTexImage")
        tex.image = image
        nt.links.new(tex.outputs["Color"], emit.inputs["Color"])
    if alpha_path and os.path.exists(alpha_path):
        alpha = nt.nodes.new("ShaderNodeTexImage")
        alpha.image = bpy.data.images.load(alpha_path, check_existing=True)
        alpha.image.colorspace_settings.name = "Non-Color"
        clear = nt.nodes.new("ShaderNodeBsdfTransparent")
        mix = nt.nodes.new("ShaderNodeMixShader")
        nt.links.new(alpha.outputs["Color"], mix.inputs[0])
        nt.links.new(clear.outputs[0], mix.inputs[1])
        nt.links.new(emit.outputs[0], mix.inputs[2])
        nt.links.new(mix.outputs[0], out.inputs["Surface"])
        for attr, value in (("blend_method", "HASHED"), ("surface_render_method", "DITHERED")):
            try:
                setattr(mat, attr, value)
            except (AttributeError, TypeError):
                pass
    else:
        nt.links.new(emit.outputs[0], out.inputs["Surface"])
    mat.use_backface_culling = False
    return mat


class Soup:
    """Triangles of one material group: positions per corner, UVs per corner, material slot per triangle."""
    def __init__(self, pos, uv, mat):
        self.pos, self.uv, self.mat = pos, uv, mat  # (n, 3, 3), (n, 3, 2), (n,)

    def __len__(self):
        return len(self.mat)

    def pick(self, mask):
        return Soup(self.pos[mask], self.uv[mask], self.mat[mask])

    def centroids(self):
        return self.pos.mean(axis=1)

    def areas(self):
        return 0.5 * np.linalg.norm(np.cross(self.pos[:, 1] - self.pos[:, 0], self.pos[:, 2] - self.pos[:, 0]), axis=1)


def read_scan(spec, seed):
    """Imports the scan and returns (soup in metres, Z up; flat unlit copies of its materials; the materials)."""
    if spec["src"].startswith("cueva:"):
        rock = spec["src"][6:]
        bpy.ops.import_scene.fbx(filepath=os.path.join(CAVE, rock, rock + "_2k.fbx"))
    else:
        bpy.ops.import_scene.gltf(filepath=os.path.join(SRC, spec["src"], spec["src"] + "_2k.gltf"))
    objs = [o for o in bpy.context.scene.objects if o.type == "MESH" and any(n in o.name for n in spec["nodes"])]
    if not objs:
        raise RuntimeError(f"no node of {spec['nodes']} in {spec['src']}: {[o.name for o in bpy.context.scene.objects]}")
    mats, parts = [], []
    dg = bpy.context.evaluated_depsgraph_get()
    for o in objs:
        me = o.evaluated_get(dg).to_mesh()
        me.calc_loop_triangles()
        n = len(me.loop_triangles)
        tri_v = np.empty(n * 3, dtype=np.int32)
        tri_l = np.empty(n * 3, dtype=np.int32)
        tri_m = np.empty(n, dtype=np.int32)
        me.loop_triangles.foreach_get("vertices", tri_v)
        me.loop_triangles.foreach_get("loops", tri_l)
        me.loop_triangles.foreach_get("material_index", tri_m)
        co = np.empty(len(me.vertices) * 3, dtype=np.float32)
        me.vertices.foreach_get("co", co)
        co = co.reshape(-1, 3)
        world = np.array(o.matrix_world, dtype=np.float32)
        co = co @ world[:3, :3].T + world[:3, 3]
        uv = np.zeros(len(me.loops) * 2, dtype=np.float32)
        if me.uv_layers.active:
            me.uv_layers.active.data.foreach_get("uv", uv)
        uv = uv.reshape(-1, 2)
        remap = np.zeros(max(1, len(o.material_slots)), dtype=np.int32)
        for i, slot in enumerate(o.material_slots):
            if slot.material not in mats:
                mats.append(slot.material)
            remap[i] = mats.index(slot.material)
        pos = co[tri_v].reshape(n, 3, 3)
        # every node on its own foot: the scan lines its plants up in a row
        flat = pos.reshape(-1, 3)
        pos = pos - np.array([(flat[:, 0].min() + flat[:, 0].max()) / 2, (flat[:, 1].min() + flat[:, 1].max()) / 2, flat[:, 2].min()], dtype=np.float32)
        parts.append(Soup(pos, uv[tri_l].reshape(n, 3, 2), remap[tri_m]))
    if spec["patch"]:
        copies, spread, lo, hi = spec["patch"]
        rng = np.random.default_rng(seed)
        placed = []
        for _ in range(copies):
            part = parts[rng.integers(len(parts))]
            turn, size = rng.uniform(0, 2 * math.pi), rng.uniform(lo, hi)
            c, s_ = math.cos(turn) * size, math.sin(turn) * size
            rot = np.array([[c, -s_, 0], [s_, c, 0], [0, 0, size]], dtype=np.float32)
            shift = np.array([rng.uniform(-spread, spread) / 2, rng.uniform(-spread, spread) / 2, 0], dtype=np.float32)
            placed.append(Soup(part.pos @ rot.T + shift, part.uv, part.mat))
        parts = placed
    soup = Soup(np.concatenate([p.pos for p in parts]), np.concatenate([p.uv for p in parts]), np.concatenate([p.mat for p in parts]))
    flats = []
    for m in mats:
        image = base_image(m)
        alpha = None
        if image and image.filepath:
            path = bpy.path.abspath(image.filepath)
            alpha = path.replace("_diff_2k.jpg", "_alpha_2k.png")
            alpha = alpha if alpha != path else None
        flats.append(flat_material("plano_" + (m.name if m else "x"), image, alpha))
    for o in list(bpy.context.scene.objects):
        o.hide_render = True
        o.hide_viewport = True
    return soup, flats, mats


def make_object(name, soup, materials):
    """A mesh object from a triangle soup, corners welded by position and UV."""
    n = len(soup)
    key = np.concatenate([soup.pos.reshape(-1, 3), soup.uv.reshape(-1, 2)], axis=1)
    uniq, inverse = np.unique(np.round(key, 5), axis=0, return_inverse=True)
    inverse = inverse.reshape(-1)
    me = bpy.data.meshes.new(name)
    me.vertices.add(len(uniq))
    me.vertices.foreach_set("co", uniq[:, :3].astype(np.float32).reshape(-1))
    me.loops.add(n * 3)
    me.loops.foreach_set("vertex_index", inverse.astype(np.int32))
    me.polygons.add(n)
    me.polygons.foreach_set("loop_start", np.arange(0, n * 3, 3, dtype=np.int32))
    me.polygons.foreach_set("loop_total", np.full(n, 3, dtype=np.int32))
    me.polygons.foreach_set("material_index", soup.mat.astype(np.int32))
    me.polygons.foreach_set("use_smooth", np.ones(n, dtype=bool))
    layer = me.uv_layers.new(name="UVMap")
    layer.data.foreach_set("uv", soup.uv.astype(np.float32).reshape(-1))
    for m in materials:
        me.materials.append(m)
    me.update()
    me.validate()
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    return obj


def drop(obj):
    me = obj.data
    bpy.data.objects.remove(obj, do_unlink=True)
    if me and me.users == 0:
        bpy.data.meshes.remove(me)


# ---------------------------------------------------------------- rendering cards

def render_tile(scene, cam, centre, right, up, back, size, res_x, res_y, path):
    """Orthographic picture of whatever is visible, looking along -back; `size` spans the larger side."""
    m = Matrix.Identity(4)
    for i, axis in enumerate((right, up, back)):
        for r in range(3):
            m[r][i] = float(axis[r])
    eye = np.asarray(centre) + np.asarray(back) * 500.0
    for r in range(3):
        m[r][3] = float(eye[r])
    cam.matrix_world = m
    cam.data.ortho_scale = float(size)
    scene.render.resolution_x, scene.render.resolution_y = res_x, res_y
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    img = bpy.data.images.load(path)
    px = np.empty(res_x * res_y * 4, dtype=np.float32)
    img.pixels.foreach_get(px)
    bpy.data.images.remove(img)
    return px.reshape(res_y, res_x, 4)


def bleed(rgba):
    """Pushes colour into the transparent part and firms up the alpha."""
    rgb, a = rgba[..., :3].copy(), rgba[..., 3].copy()
    solid = a > 0.02
    rgb[~solid] = 0
    filled = solid.copy()
    for _ in range(BLEED_STEPS):
        acc = np.zeros_like(rgb)
        cnt = np.zeros(a.shape, dtype=np.float32)
        for dy, dx in ((0, 1), (0, -1), (1, 0), (-1, 0)):
            acc += np.roll(rgb * filled[..., None], (dy, dx), axis=(0, 1))
            cnt += np.roll(filled, (dy, dx), axis=(0, 1))
        grow = (~filled) & (cnt > 0)
        rgb[grow] = acc[grow] / cnt[grow][:, None]
        filled |= grow
    if not filled.all() and solid.any():
        rgb[~filled] = rgb[solid].mean(axis=0)
    out = np.empty_like(rgba)
    out[..., :3] = rgb
    out[..., 3] = np.power(np.clip(a, 0, 1), ALPHA_GAMMA)
    return out


def save_png(path, rgba):
    h, w = rgba.shape[:2]
    img = bpy.data.images.new("out", w, h, alpha=True)
    img.alpha_mode = "STRAIGHT"
    img.pixels.foreach_set(np.clip(rgba, 0, 1).astype(np.float32).reshape(-1))
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    bpy.data.images.remove(img)


def kmeans(points, weights, k, seed):
    rng = np.random.default_rng(seed)
    k = max(1, min(k, len(points)))
    sample = points if len(points) <= KMEANS_SAMPLE else points[rng.choice(len(points), KMEANS_SAMPLE, replace=False, p=weights / weights.sum())]
    centres = sample[rng.choice(len(sample), k, replace=False)].copy()
    for _ in range(KMEANS_STEPS):
        label = nearest(sample, centres)
        for c in range(k):
            pick = sample[label == c]
            if len(pick):
                centres[c] = pick.mean(axis=0)
    return nearest(points, centres), k


def nearest(points, centres):
    out = np.empty(len(points), dtype=np.int32)
    for s in range(0, len(points), 100000):
        chunk = points[s:s + 100000]
        d = ((chunk[:, None, :] - centres[None, :, :]) ** 2).sum(axis=2)
        out[s:s + 100000] = d.argmin(axis=1)
    return out


class CardSet:
    def __init__(self):
        self.pos, self.uv, self.tiles = [], [], []

    def quad(self, centre, ax, ay, w, h, rect):
        u0, v0, u1, v1 = rect
        c = np.asarray(centre)
        corners = [c - ax * w / 2 - ay * h / 2, c + ax * w / 2 - ay * h / 2, c + ax * w / 2 + ay * h / 2, c - ax * w / 2 + ay * h / 2]
        uvs = [(u0, v0), (u1, v0), (u1, v1), (u0, v1)]
        for tri in ((0, 1, 2), (0, 2, 3)):
            self.pos.append([corners[i] for i in tri])
            self.uv.append([uvs[i] for i in tri])

    def soup(self):
        n = len(self.pos)
        return Soup(np.array(self.pos, dtype=np.float32).reshape(n, 3, 3), np.array(self.uv, dtype=np.float32).reshape(n, 3, 2), np.zeros(n, dtype=np.int32))


def build_cards(scene, cam, foliage, flats, counts, atlas_px, cross, upright, seed, tag):
    """Clusters the foliage twice (LOD0, LOD1), renders every cluster into one atlas and returns (soup0, soup1, atlas)."""
    total = counts[0] + counts[1]
    grid = int(math.ceil(math.sqrt(total)))
    tile = atlas_px // grid
    atlas = np.zeros((grid * tile, grid * tile, 4), dtype=np.float32)
    cent, area = foliage.centroids(), foliage.areas() + 1e-9
    sets, slot = [], 0
    for lod, k in enumerate(counts):
        cards = CardSet()
        label, k = kmeans(cent * (np.array([1.0, 1.0, 0.0]) if upright else 1.0), area, k, seed + lod)
        for c in range(k):
            mask = label == c
            if not mask.any():
                continue
            part = foliage.pick(mask)
            pts = part.pos.reshape(-1, 3)
            mean = pts.mean(axis=0)
            if upright:
                # Standing card: up is the world's, across is the cluster's long side on the ground.
                _, _, vt = np.linalg.svd((pts - mean)[:, :2], full_matrices=False)
                e1 = np.array([vt[0][0], vt[0][1], 0.0])
                e2 = np.array([0.0, 0.0, 1.0])
            else:
                _, _, vt = np.linalg.svd(pts - mean, full_matrices=False)
                e1, e2 = vt[0], vt[1]
                # Upright picture: the axis closer to vertical is the tile's up.
                if abs(e1[2]) > abs(e2[2]):
                    e1, e2 = e2, e1
                if e2[2] < 0:
                    e2 = -e2
            e3 = np.cross(e1, e2)
            e3 /= np.linalg.norm(e3) + 1e-9
            e1 = np.cross(e2, e3)
            local = (pts - mean) @ np.stack([e1, e2, e3], axis=1)
            lo, hi = local.min(axis=0), local.max(axis=0)
            w, h, d = (hi - lo) * CARD_PAD + 1e-4
            centre = mean + e1 * (lo[0] + hi[0]) / 2 + e2 * (lo[1] + hi[1]) / 2 + e3 * (lo[2] + hi[2]) / 2
            size = max(w, h)
            obj = make_object("racimo", part, flats)
            px = render_tile(scene, cam, centre, e1, e2, e3, size, tile, tile, os.path.join(TMP, f"{tag}_{slot}.png"))
            drop(obj)
            col, row = slot % grid, slot // grid
            atlas[row * tile:(row + 1) * tile, col * tile:(col + 1) * tile] = px
            inset = 0.5 / tile
            rect = ((col + 0.5 - 0.5 * w / size) / grid + inset / grid, (row + 0.5 - 0.5 * h / size) / grid + inset / grid,
                    (col + 0.5 + 0.5 * w / size) / grid - inset / grid, (row + 0.5 + 0.5 * h / size) / grid - inset / grid)
            cards.quad(centre, e1, e2, w, h, rect)
            if cross and (upright or d > CROSS_MIN_DEPTH * h):
                cards.quad(centre, e3, e2, max(d, 0.5 * w), h, rect)
            slot += 1
        sets.append(cards.soup())
    return sets[0], sets[1], bleed(atlas)


def build_billboard(scene, cam, everything, flats, tag):
    """Two crossed quads with the whole plant seen from the front and from the side."""
    pts = everything.pos.reshape(-1, 3)
    lo, hi = pts.min(axis=0), pts.max(axis=0)
    height = hi[2] - lo[2]
    width = max(hi[0] - lo[0], hi[1] - lo[1]) * 1.02
    res_x, res_y = (512, 1024) if height > 1.3 * width else (512, 512)
    size = max(height, width * res_y / res_x) * 1.02
    quad_w = size * res_x / res_y
    centre = np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2] + height / 2])
    obj = make_object("todo", everything, flats)
    atlas = np.zeros((res_y, res_x * 2, 4), dtype=np.float32)
    cards = CardSet()
    up = np.array([0.0, 0.0, 1.0])
    for i, (right, back) in enumerate(((np.array([1.0, 0, 0]), np.array([0, -1.0, 0])), (np.array([0, 1.0, 0]), np.array([1.0, 0, 0])))):
        atlas[:, i * res_x:(i + 1) * res_x] = render_tile(scene, cam, centre, right, up, back, size, res_x, res_y, os.path.join(TMP, f"{tag}_cartel{i}.png"))
        cards.quad(centre, right, up, quad_w, size, (i * 0.5 + 0.002, 0.002, i * 0.5 + 0.498, 0.998))
    drop(obj)
    return cards.soup(), bleed(atlas)


# ---------------------------------------------------------------- wood and export

def decimated(name, soup, materials, target):
    obj = make_object(name, soup, materials)
    tris = len(soup)
    if tris > target:
        mod = obj.modifiers.new("d", "DECIMATE")
        mod.ratio = target / tris
        bpy.context.view_layer.objects.active = obj
        bpy.ops.object.modifier_apply(modifier=mod.name)
    return obj


def tri_count(obj):
    obj.data.calc_loop_triangles()
    return len(obj.data.loop_triangles)


def export(path, objs):
    for o in bpy.context.scene.objects:
        o.select_set(False)
    for o in objs:
        o.hide_viewport = False
        o.select_set(True)
        o.data.name = o.name
    bpy.context.view_layer.objects.active = objs[0]
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"MESH"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=True, axis_forward="-Z", axis_up="Y",
        mesh_smooth_type="OFF", use_mesh_modifiers=True, use_tspace=False,
        add_leaf_bones=False, bake_anim=False, use_custom_props=False,
        path_mode="STRIP", use_metadata=False)


def copy_bark(spec, name, mat, out):
    """The scan's own colour and normal maps, for the wood (or the whole of a solid piece)."""
    if spec["src"].startswith("cueva:"):
        rock = spec["src"][6:]
        diff = os.path.join(CAVE, rock, "textures", rock + "_diff_2k.jpg")
    else:
        image = base_image(mat)
        if not image:
            return
        diff = bpy.path.abspath(image.filepath)
    shutil.copyfile(diff, os.path.join(out, f"{name}_corteza_base.jpg"))
    nor = diff.replace("_diff_", "_nor_gl_")
    if os.path.exists(nor):
        shutil.copyfile(nor, os.path.join(out, f"{name}_corteza_nor.jpg"))


def built_trunk(wood, height, radius, mat):
    """A tapered trunk with a flared foot that follows the middle of the scan's own wood."""
    cent = wood.centroids()
    centres, last = [], np.zeros(2)
    for i in range(TRUNK_RINGS):
        z = height * TRUNK_TOP * i / (TRUNK_RINGS - 1)
        near = cent[np.abs(cent[:, 2] - z) < height / (2 * TRUNK_RINGS)]
        if len(near):
            last = np.median(near[:, :2], axis=0)
        centres.append((last[0], last[1], z))
    # A straight line through those middles: the median jumps to a branch now and then, and a conifer's trunk is straight.
    zs = np.array([c[2] for c in centres])
    fit_x, fit_y = np.polyfit(zs, [c[0] for c in centres], 1), np.polyfit(zs, [c[1] for c in centres], 1)
    centres = [(float(np.polyval(fit_x, z)), float(np.polyval(fit_y, z)), float(z)) for z in zs]
    centres[0] = (centres[0][0], centres[0][1], -0.35)  # under the ground: the tree may stand on a slope
    rings = []
    for x, y, z in centres:
        t = max(z, 0.0) / height
        r = radius * (1.0 - t / TRUNK_TOP * 0.92) * (1.0 + 0.4 * math.exp(-max(z, 0.0) / 0.45))
        rings.append([(x + r * math.cos(2 * math.pi * k / TRUNK_SIDES), y + r * math.sin(2 * math.pi * k / TRUNK_SIDES), z,
                       2.0 * k / TRUNK_SIDES, z / TRUNK_BARK_METRES) for k in range(TRUNK_SIDES + 1)])
    pos, uv = [], []
    for a, b in zip(rings[:-1], rings[1:]):
        for k in range(TRUNK_SIDES):
            quad = (a[k], a[k + 1], b[k + 1], b[k])
            for tri in ((0, 1, 2), (0, 2, 3)):
                pos.append([quad[i][:3] for i in tri])
                uv.append([quad[i][3:] for i in tri])
    n = len(pos)
    return Soup(np.array(pos, dtype=np.float32), np.array(uv, dtype=np.float32), np.full(n, mat, dtype=np.int32))


def build(name, spec):
    scene = reset()
    cam_data = bpy.data.cameras.new("cam")
    cam_data.type = "ORTHO"
    cam_data.clip_start, cam_data.clip_end = 0.1, 2000.0
    cam = bpy.data.objects.new("cam", cam_data)
    scene.collection.objects.link(cam)
    scene.camera = cam

    seed = sum(ord(c) for c in name)
    soup, flats, mats = read_scan(spec, seed)
    names = [m.name if m else "" for m in mats]
    is_wood = np.array([spec["solid"] is not None or any(n == w or n.endswith("_" + w) for w in spec["wood_mats"]) for n in names])
    wood_mask = is_wood[soup.mat]

    # Stand on the ground at the trunk's foot (or the middle of the footprint), scaled to the wanted height.
    pts = soup.pos.reshape(-1, 3)
    lo, hi = pts.min(axis=0), pts.max(axis=0)
    foot_src = soup.pos[wood_mask].reshape(-1, 3) if wood_mask.any() and spec["solid"] is None else pts
    low = foot_src[foot_src[:, 2] < lo[2] + 0.04 * (hi[2] - lo[2]) + 1e-4]
    origin = np.array([low[:, 0].mean(), low[:, 1].mean(), lo[2]]) if spec["solid"] is None else np.array([(lo[0] + hi[0]) / 2, (lo[1] + hi[1]) / 2, lo[2]])
    scale = spec["height"] / (hi[2] - lo[2]) if spec["height"] else spec["scale"]
    soup.pos = ((soup.pos - origin) * scale).astype(np.float32)
    if spec["dense"] > 1 and (~wood_mask).any():
        leaves = soup.pick(~wood_mask)
        extra = []
        for i in range(1, spec["dense"]):
            turn, size = 2 * math.pi * i / spec["dense"] + 0.4, 1.0 - 0.07 * i
            c, s_ = math.cos(turn) * size, math.sin(turn) * size
            rot = np.array([[c, -s_, 0], [s_, c, 0], [0, 0, size]], dtype=np.float32)
            extra.append(Soup(leaves.pos @ rot.T, leaves.uv, leaves.mat))
        soup = Soup(np.concatenate([soup.pos] + [e.pos for e in extra]), np.concatenate([soup.uv] + [e.uv for e in extra]),
                    np.concatenate([soup.mat] + [e.mat for e in extra]))
        wood_mask = is_wood[soup.mat]
    if spec["trunk"] > 0 and wood_mask.any():
        trunk = built_trunk(soup.pick(wood_mask), (hi[2] - lo[2]) * scale, spec["trunk"], int(np.argmax(is_wood)))
        soup = Soup(np.concatenate([soup.pos, trunk.pos]), np.concatenate([soup.uv, trunk.uv]), np.concatenate([soup.mat, trunk.mat]))
        wood_mask = is_wood[soup.mat]
    height = (hi[2] - lo[2]) * scale

    out = os.path.join(OUT, name)
    os.makedirs(out, exist_ok=True)
    os.makedirs(TMP, exist_ok=True)
    objs, info = [], {"src": spec["src"], "height": round(float(height), 2)}

    if spec["solid"] is not None:
        for lod, target in enumerate(spec["solid"]):
            o = decimated(f"{name}_lod{lod}_madera", soup, [mats[0]], target)
            info[f"lod{lod}"] = tri_count(o)
            objs.append(o)
        copy_bark(spec, name, mats[0], out)
    else:
        wood, foliage = soup.pick(wood_mask), soup.pick(~wood_mask)
        if spec["clear"] > 0 and len(wood):
            keep = foliage.centroids()[:, 2] > spec["clear"] * height
            foliage = foliage.pick(keep)
        cards0, cards1, atlas = build_cards(scene, cam, foliage, flats, spec["cards"], spec["atlas"], spec["cross"], spec["upright"], seed, name)
        save_png(os.path.join(out, f"{name}_hojas.png"), atlas)
        info["lod0"], info["lod1"] = len(cards0), len(cards1)
        if len(wood):
            wood_mat = mats[int(np.argmax(is_wood))]
            for lod, target in enumerate(spec["wood"]):
                o = decimated(f"{name}_lod{lod}_madera", wood, [wood_mat] * len(mats), target)
                info[f"lod{lod}"] += tri_count(o)
                objs.append(o)
            copy_bark(spec, name, wood_mat, out)
        objs.append(make_object(f"{name}_lod0_hojas", cards0, []))
        objs.append(make_object(f"{name}_lod1_hojas", cards1, []))

    for o in objs:
        o.hide_render = True
    if spec["bill"]:
        cards, atlas = build_billboard(scene, cam, soup, flats, name)
        save_png(os.path.join(out, f"{name}_cartel.png"), atlas)
        objs.append(make_object(f"{name}_lod2", cards, []))
        info["lod2"] = len(cards)

    # Blender is Z up; the exporter turns it to Unity's Y up.
    export(os.path.join(out, f"{name}.fbx"), objs)
    pts = soup.pos.reshape(-1, 3)
    info["radius"] = round(float(np.abs(pts[:, :2]).max()), 2)
    print("PLANT", name, json.dumps(info), flush=True)
    return info


def main():
    wanted = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    report = json.load(open(REPORT)) if os.path.exists(REPORT) else {}
    for name, spec in PLANTS.items():
        if wanted and name not in wanted:
            continue
        try:
            report[name] = build(name, spec)
        except Exception as e:  # keep going: one bad scan must not lose the rest of a long run
            import traceback
            traceback.print_exc()
            print("FAILED", name, e, flush=True)
        json.dump(report, open(REPORT, "w"), indent=1)
    shutil.rmtree(TMP, ignore_errors=True)


if __name__ == "__main__":
    main()
