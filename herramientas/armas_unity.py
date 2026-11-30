"""Copies the weapon parts (herramientas/blender/armas_piezas.py, `-- nofoto fbx`) into Unity: the FBX as they are, the maps packed
to what the game uses, and piezas.json cut down to what WeaponModel.Pieces.cs reads. Run from anywhere: python herramientas/armas_unity.py"""
import json
import os
import shutil
import struct
import zlib

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "herramientas", "blender", "salida", "Armas", "unity")
DST = os.path.join(ROOT, "Juego", "Assets", "Resources", "Armas")
TEX = os.path.join(DST, "texturas")
GRAIN = .30         # of the brushed grain left in the metal's colour: whole, pale metals read as painted wood
GRAIN_GLOSS = 2.2   # of the same grain carried into the smoothness, where a brushed metal shows it
SMUDGE = .080       # smoothness: slow smudges over the metal
CURVED_FROM_COMMON = ("hoja_sable", "hoja_falchion")     # a curved Common sword needs a single edge
METAL = .90         # whole metal goes black where there is nothing to reflect (a dungeon)


def read(name, mode):
    return np.asarray(Image.open(os.path.join(SRC, "texturas", name)).convert(mode)).astype(np.float32) / 255


def save(a, name):
    im = Image.fromarray((np.clip(a, 0, 1) * 255 + .5).astype(np.uint8))
    im.save(os.path.join(TEX, name), **({"quality": 93, "subsampling": 0} if name.endswith("jpg") else {"optimize": True}))


def smudges(n, seed):
    """Tiling slow noise, mean 0, about -1 to 1."""
    rng = np.random.default_rng(seed)
    f = np.fft.fftfreq(n) * n
    r = np.hypot(*np.meshgrid(f, f))
    s = np.fft.ifft2(np.fft.fft2(rng.standard_normal((n, n))) * np.where(r > 0, 1 / np.maximum(r, 2) ** 1.5, 0) * (r < 60)).real
    return s / np.abs(s).max()


def fbx_nodes(b, o, end, big):
    head = 25 if big else 13
    while o < end:
        e, n, _ = struct.unpack_from("<QQQ" if big else "<III", b, o)
        if e == 0:
            return
        nl = b[o + head - 1]
        p, props = o + head + nl, []
        for _ in range(n):
            t = chr(b[p])
            p += 1
            if t in "SR":
                k = struct.unpack_from("<I", b, p)[0]
                props.append(b[p + 4:p + 4 + k])
                p += 4 + k
            elif t in "fdilb":
                _, packed, k = struct.unpack_from("<III", b, p)
                d = b[p + 12:p + 12 + k]
                p += 12 + k
                props.append(np.frombuffer(zlib.decompress(d) if packed else d, {"f": "<f4", "d": "<f8", "i": "<i4", "l": "<i8", "b": "i1"}[t]))
            else:
                f = {"Y": "<h", "C": "<b", "I": "<i", "F": "<f", "D": "<d", "L": "<q"}[t]
                props.append(struct.unpack_from(f, b, p)[0])
                p += struct.calcsize(f)
        yield b[o + head:o + head + nl].decode(), props, p, e
        o = e


def submeshes(path):
    """Per mesh of an FBX, its material slots in the order Unity makes them submeshes: that of the first polygon of each."""
    with open(path, "rb") as fh:
        b = fh.read()
    big, out = struct.unpack_from("<I", b, 23)[0] >= 7500, {}
    for n, _, o, e in fbx_nodes(b, 27, len(b), big):
        for n2, p2, o2, e2 in fbx_nodes(b, o, e, big) if n == "Objects" else ():
            for n3, _, o3, e3 in fbx_nodes(b, o2, e2, big) if n2 == "Geometry" else ():
                for n4, p4, _, _ in fbx_nodes(b, o3, e3, big) if n3 == "LayerElementMaterial" else ():
                    if n4 == "Materials":
                        out[p2[1].split(b"\0")[0].decode()] = list(dict.fromkeys(p4[0].tolist()))
    return out


def main():
    os.makedirs(TEX, exist_ok=True)
    order = {}
    for f in ("hojas", "guardas", "punos", "pomos", "escudos"):
        order.update(submeshes(os.path.join(SRC, f + ".fbx")))
        shutil.copyfile(os.path.join(SRC, f + ".fbx"), os.path.join(DST, f + ".fbx"))
    # One metal for blade, edge and trim: neutral and near white (the tint is the metal's own colour), the grain mostly in the gloss.
    base, gloss = read("armas_k_metal_base.png", "L"), read("armas_k_metal_ms.png", "RGBA")[..., 3]
    grain = base - base.mean()
    save(.96 + grain * GRAIN, "metal_base.jpg")
    g = .86 + (gloss - gloss.mean()) + grain * GRAIN_GLOSS * .5 + smudges(base.shape[0], 3) * SMUDGE
    save(np.dstack([np.full_like(g, METAL)] * 3 + [g]), "metal_ms.png")
    save(read("armas_k_metal_nor.png", "RGB"), "metal_nor.jpg")
    a = read("armas_k_adorno_base.png", "L")
    save(.96 + (a - a.mean()) * 1.5, "adorno_base.jpg")
    a = read("armas_k_alambre_base.png", "L")
    save(a / a.max(), "alambre_base.jpg")
    save(read("armas_k_alambre_nor.png", "RGB"), "alambre_nor.jpg")
    for q in ("base", "nor"):
        save(read("armas_k_cuero_%s.png" % q, "RGB"), "cuero_%s.jpg" % q)
        if q == "nor":
            save(read("armas_k_pintura_nor.png", "RGB"), "pintura_nor.jpg")
    for n in ("cuero", "pintura"):
        save(read("armas_k_%s_ms.png" % n, "RGBA"), n + "_ms.png")
    for c in ("rojo", "azul", "verde", "negro", "crema"):
        save(read("armas_k_pintura_%s_base.png" % c, "RGB"), "pintura_%s.jpg" % c)

    with open(os.path.join(SRC, "piezas.json"), encoding="utf-8") as fh:
        d = json.load(fh)
    out = []
    for p in d["piezas"]:
        if p["nombre"] in CURVED_FROM_COMMON:
            p["rareza_minima"] = 0
        r = p.get("largo_rango") or [0, 0]
        m = p.get("medidas") or [0, 0]
        out.append({"name": p["nombre"], "file": p["archivo"][:-4], "rarity": p["rareza_minima"], "slots": [p["ranuras"][i] for i in order[p["nombre"]]] if len(p["ranuras"]) > 1 else p["ranuras"], "families": p.get("familias", []), "types": p.get("tipos", []),
                    "length": p.get("largo", 0), "lengthMin": r[0], "lengthMax": r[1], "stretch": p.get("estira") or [], "oneEdge": bool(p.get("un_filo")), "curveSign": p.get("curva_signo", 1),
                    "half": p.get("media_envergadura", 0), "stretchX": p.get("estira_x") or [], "gripNominal": p.get("puno_nominal", 0), "part": p.get("parte", ""), "outline": p.get("contorno", ""),
                    "centre": p.get("centro", 0), "width": m[0], "height": m[1], "curveZ": p.get("curva_z", 0), "hand": p.get("mano") or [], "min": p["min"], "max": p["max"], "triangles": p["triangulos"]})
    with open(os.path.join(DST, "piezas.json"), "w", encoding="utf-8", newline="\n") as fh:
        fh.write('{"pieces": [\n' + ",\n".join(json.dumps(e) for e in out) + "\n]}\n")
    size = lambda p: sum(os.path.getsize(os.path.join(w, f)) for w, _, fs in os.walk(p) for f in fs if not f.endswith(".meta"))
    print("%.1f MB on disk" % (size(DST) / 1e6))


main()
