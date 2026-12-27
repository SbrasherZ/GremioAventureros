"""Sheets of armaduras.py for the vote: one per set (today | A | B | C) and one with the three sets in each look.   python -B hoja_armaduras.py   -> docs/galeria/gremio_nuevo/armaduras_*.jpg"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT, HERE
IN = os.path.join(HERE, "salida", "armaduras"); BG, INK = (24, 22, 26), (245, 236, 220); G = 10
LOOK = {"hoy": "HOY", "A": "A · realista", "B": "B · anime", "C": "C · mezcla"}; KIT = {"placas": "Placas (Caballero)", "cuero": "Cuero (Halcón)", "tela": "Tela (Custodia)"}


def shot(kit, view, look, w, h):
    im = Image.open(os.path.join(IN, f"{kit}_{view}_{look}.png")).convert("RGB")
    if view == "entera": c = im.width * .06; im = im.crop((int(c), 0, int(im.width - c), im.height))
    k = max(w / im.width, h / im.height); im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS); x, y = (im.width - w) // 2, (im.height - h) // 2; return im.crop((x, y, x + w, y + h))


def kit(k):
    a, b, h = 620, 700, 1410; W = Image.new("RGB", (4 * (a + b) + 7 * G + 3 * 14, h + 80), BG); d = ImageDraw.Draw(W); x = 0
    for l in LOOK:
        d.text((x + 24, 12), LOOK[l] + (f"   {KIT[k]}" if l == "hoy" else ""), font=F(42), fill=INK); W.paste(shot(k, "entera", l, a, h), (x, 80)); half = (h - G) // 2
        for i, v in enumerate(("pecho", "detalle")): W.paste(shot(k, v, l, b, half), (x + a + G, 80 + i * (half + G)))
        x += a + b + G + 24
    W.save(os.path.join(OUT, f"armaduras_{k}.jpg"), quality=91); print(W.size)


def vote():
    w, h = 600, 1370; W = Image.new("RGB", (9 * w + 8 * G + 60, h + 80), BG); d = ImageDraw.Draw(W)
    for i, (k, l) in enumerate((k, l) for l in "ABC" for k in KIT):
        x = i * (w + G) + 30 * (i // 3); W.paste(shot(k, "entera", l, w, h), (x, 80))
        if i % 3 == 0: d.text((x + 24, 12), LOOK[l], font=F(44), fill=INK)
    W.save(os.path.join(OUT, "armaduras_votacion.jpg"), quality=91); print(W.size)


if __name__ == "__main__": [kit(k) for k in KIT]; vote()
