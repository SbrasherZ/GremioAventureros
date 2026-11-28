"""Downloads the Poly Haven (CC0) scans of the outdoor errand zones: plant models as glTF 2k with their maps, the
separate alpha maps the glTF packages leave out, and the ground and wall surfaces (colour, OpenGL normal, roughness, AO).

Usage: python -I herramientas/descargar_entorno.py [out]
Default out: herramientas/blender/descargas/entorno (outside git). Files already there are kept.
Then: herramientas/blender/entorno_vegetacion.py builds the plants, herramientas/pbr_edificios.py packs the surfaces
(python -I herramientas/pbr_edificios.py <out>/texturas <staging>/Juego/Assets/Resources/Terceros/Edificios).
Origin and licence of every asset: Juego/Assets/Terceros/LEEME.md.
"""
import json
import os
import sys
import urllib.request

MODELS = ("fir_sapling pine_sapling_small island_tree_01 island_tree_02 island_tree_03 tree_small_02 searsia_lucida "
          "searsia_burchellii dead_tree_trunk_02 dead_tree_trunk tree_stump_01 tree_stump_02 shrub_02 shrub_03 shrub_04 "
          "wild_rooibos_bush fern_02 nettle_plant weed_plant_02 shrub_sorrel_01 dandelion_01 flower_empodium flower_gazania "
          "flower_ursinia periwinkle_plant grass_medium_01 grass_medium_02 grass_bermuda_01 dry_branches_medium_01").split()
TEXTURES = "forest_ground_04 brown_mud_03 sparse_grass mossy_stone_wall wood_trunk_wall pine_bark".split()
API = "https://api.polyhaven.com/files/"
AGENT = {"User-Agent": "asset-fetch/1.0"}


def get(url, path):
    if os.path.exists(path) and os.path.getsize(path) > 0:
        return
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=120) as r, open(path + ".part", "wb") as f:
        while True:
            block = r.read(1 << 20)
            if not block:
                break
            f.write(block)
    os.replace(path + ".part", path)


def files(asset):
    with urllib.request.urlopen(urllib.request.Request(API + asset, headers=AGENT), timeout=60) as r:
        return json.load(r)


def main():
    here = os.path.dirname(os.path.abspath(__file__))
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(here, "blender", "descargas", "entorno")
    for asset in MODELS:
        listing = files(asset)
        gltf = listing["gltf"]["2k"]["gltf"]
        folder = os.path.join(out, "modelos", asset)
        get(gltf["url"], os.path.join(folder, asset + "_2k.gltf"))
        for rel, entry in gltf["include"].items():
            get(entry["url"], os.path.join(folder, rel))
        for key, entry in listing.items():
            if key.lower().endswith("alpha"):  # "twig_alpha" -> <asset>_twig_alpha_2k.png, "Alpha" -> <asset>_alpha_2k.png
                prefix = key[:-len("alpha")].rstrip("_")
                name = f"{asset}_{prefix}_alpha_2k.png" if prefix else f"{asset}_alpha_2k.png"
                get(entry["2k"]["png"]["url"], os.path.join(folder, "textures", name))
        print(asset, flush=True)
    for asset in TEXTURES:
        listing = files(asset)
        for key, name in (("Diffuse", "diff"), ("nor_gl", "nor_gl"), ("Rough", "rough"), ("AO", "ao")):
            if key in listing:
                get(listing[key]["2k"]["jpg"]["url"], os.path.join(out, "texturas", asset, f"{asset}_{name}_2k.jpg"))
        print(asset, flush=True)


if __name__ == "__main__":
    main()
