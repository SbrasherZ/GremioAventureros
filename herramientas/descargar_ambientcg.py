"""Downloads ambientCG (CC0 1.0, https://docs.ambientcg.com/license/) materials at 2K JPG, second fixed source after
Poly Haven (docs/investigacion/texturas_fuentes.md). Mostly fabrics and leathers, where Poly Haven has few.

Usage:
  python -I herramientas/descargar_ambientcg.py --lista Leather      list ids and tags of a category (Fabric, Leather, Carpet...)
  python -I herramientas/descargar_ambientcg.py Leather037 Fabric062 [--out DIR]

Maps land next to the Poly Haven ones (herramientas/blender/descargas/polyhaven, outside git) with the same naming, so
taller/look.py and pbr_mat read them unchanged: acg_<id>_albedo_2k.jpg, _nor_gl_2k.jpg, _rough_2k.jpg, _ao_2k.jpg
(src name in TELAS / CUEROS: "acg_leather037"). Files already there are kept.
Note every asset used in the game in Juego/Assets/Terceros/LEEME.md (origin + CC0).
"""
import io
import json
import os
import sys
import urllib.request
import zipfile

API = "https://ambientcg.com/api/v2/full_json"
AGENT = {"User-Agent": "asset-fetch/1.0"}
# zip member suffix -> our name (OpenGL normal, like Poly Haven's nor_gl; DirectX normal and displacement are skipped)
MAPS = {"_Color.jpg": "albedo", "_NormalGL.jpg": "nor_gl", "_Roughness.jpg": "rough", "_AmbientOcclusion.jpg": "ao"}


def query(**params):
    url = API + "?" + "&".join("%s=%s" % kv for kv in params.items())
    with urllib.request.urlopen(urllib.request.Request(url, headers=AGENT), timeout=60) as r:
        return json.load(r)


def lista(category):
    d = query(type="Material", category=category, include="tagData", limit=500)
    for a in d["foundAssets"]:
        print(a["assetId"], " ".join(t for t in a.get("tags", []) if not t.isdigit()))
    print(d["numberOfResults"], "en", category)


def names(asset):
    """{zip suffix: target file name}, e.g. Leather037 -> acg_leather037_albedo_2k.jpg."""
    return {suf: "acg_%s_%s_2k.jpg" % (asset.lower(), key) for suf, key in MAPS.items()}


def descarga(asset, out):
    targets = names(asset)
    if all(os.path.exists(os.path.join(out, n)) for n in targets.values()):
        print(asset, "ya está")
        return
    d = query(id=asset, include="downloadData")
    if not d["foundAssets"]:
        raise SystemExit("ambientCG no tiene %s" % asset)
    zips = d["foundAssets"][0]["downloadFolders"]["default"]["downloadFiletypeCategories"]["zip"]["downloads"]
    link = next(z["downloadLink"] for z in zips if z["attribute"] == "2K-JPG")
    with urllib.request.urlopen(urllib.request.Request(link, headers=AGENT), timeout=300) as r:
        data = r.read()
    os.makedirs(out, exist_ok=True)
    with zipfile.ZipFile(io.BytesIO(data)) as z:
        for member in z.namelist():     # untrusted archive: write only known maps, under our own names (no paths from it)
            suf = next((s for s in targets if member.endswith(s)), None)
            if suf:
                with open(os.path.join(out, targets[suf]), "wb") as f:
                    f.write(z.read(member))
    got = [n for n in targets.values() if os.path.exists(os.path.join(out, n))]
    print(asset, "->", ", ".join(got))


def main():
    args = sys.argv[1:]
    if args[:1] == ["--lista"]:
        return lista(args[1] if len(args) > 1 else "Fabric")
    out = os.path.join(os.path.dirname(os.path.abspath(__file__)), "blender", "descargas", "polyhaven")
    if "--out" in args:
        i = args.index("--out")
        out, args = args[i + 1], args[:i] + args[i + 2:]
    assert names("Leather037")["_NormalGL.jpg"] == "acg_leather037_nor_gl_2k.jpg"
    if not args:
        raise SystemExit(__doc__)
    for asset in args:
        descarga(asset, out)


if __name__ == "__main__":
    main()
