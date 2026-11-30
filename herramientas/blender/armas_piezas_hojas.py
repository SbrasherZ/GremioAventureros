"""Labels armas_piezas.py's renders: docs/galeria/armas/kit_piezas/*.jpg. Run with the system Python (Pillow)."""
import json
import os

from PIL import Image, ImageDraw

import armas_kit_hojas as hk

OUT = os.path.join(hk.GAL, "kit_piezas")
INK = [(235, 235, 235), (120, 220, 120), (110, 165, 255), (190, 130, 255)]


def part(name, size):
    im = Image.open(os.path.join(hk.TILES, "kp_%s.png" % name)).convert("RGB")
    d = ImageDraw.Draw(im)
    f = hk.font(size)
    with open(os.path.join(hk.TILES, "kp_%s.json" % name), encoding="utf-8") as fh:
        for x, y, t, r in json.load(fh):
            w = d.textlength(t, f)
            left = max(4, min(x * im.width - (0 if x < .02 else w / 2), im.width - w - 4))
            d.text((left, y * im.height), t, INK[r], f, stroke_width=2, stroke_fill=(30, 32, 36))
    return im


def sheet(fname, title, *ims):
    W = max(i.width for i in ims)
    out = Image.new("RGB", (W, 56 + sum(i.height + 6 for i in ims)), hk.BG)
    ImageDraw.Draw(out).text((14, 12), title, hk.INK, hk.font(24))
    y = 56
    for i in ims:
        out.paste(i, (0, y))
        y += i.height + 6
    os.makedirs(OUT, exist_ok=True)
    out.save(os.path.join(OUT, fname), quality=90)


if __name__ == "__main__":
    KEY = "  (blanco: Común · verde: Poco común · azul: Rara · violeta: Épica)"
    for name, title, *parts in (("hojas", "Hojas" + KEY, ("hojas", 15), ("hojas2", 20)), ("guardas_punos_pomos", "Guardas, puños y pomos" + KEY, ("guardas", 19), ("guardas2", 19)),
                                ("escudos", "Escudos: contornos, frentes, bordes, dorsos, umbos y figuras" + KEY, ("escudos", 17)), ("combinaciones", "16 armas al azar por rareza y una fila de escudos", ("combinaciones", 24))):
        if all(os.path.exists(os.path.join(hk.TILES, "kp_%s.png" % k)) for k, _ in parts):
            sheet(name + ".jpg", title, *[part(*k) for k in parts])
