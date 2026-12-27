"""Sheets for the author: the three graphics side by side and the storeroom's three sizes.   python -B hoja_calidad.py"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT
C = os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "calidad"); BG, INK = (24, 22, 26), (245, 236, 220)
def sheet(rows, name, w, crop=None):
    ims = [(t, [Image.open(os.path.join(C, p)).convert("RGB") for p in ps]) for t, ps in rows]
    ims = [(t, [i.crop(c) if c else i for i, c in zip(q, crop or [None] * len(q))]) for t, q in ims]; h = round(w * ims[0][1][0].height / ims[0][1][0].width); n = len(ims[0][1]); W = Image.new("RGB", (n * (w + 8) - 8, len(ims) * (h + 54)), BG); d = ImageDraw.Draw(W)
    for i, (t, q) in enumerate(ims):
        d.text((18, i * (h + 54) + 8), t, font=F(31), fill=INK)
        for j, im in enumerate(q): W.paste(im.resize((w, h), Image.LANCZOS), (j * (w + 8), i * (h + 54) + 54))
    W.save(os.path.join(OUT, name), quality=91); return W
sheet([(t, [f"{q}/mostrador.jpg", f"{q}/almacen_estante.jpg"]) for t, q in (("Alto · todo el detalle", "alta"), ("Medio · 70 % de los triángulos", "media"), ("Bajo · 45 % de los triángulos, sin mapas de relieve", "baja"))], "graficos_niveles.jpg", 900)
sheet([("Nivel 1 · 7 × 5 m", ["n1/almacen.jpg"]), ("Nivel 2 · 9 × 7 m", ["n2/grande.jpg"]), ("Nivel 3 · 9 × 10 m", ["n3/grande.jpg"])], "almacen_niveles.jpg", 1300)
