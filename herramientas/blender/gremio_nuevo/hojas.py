"""Puts the sheets together (system Python with Pillow): muebles.jpg, comparacion_salon.jpg, comparacion_muebles.jpg."""
import os
from PIL import Image, ImageDraw, ImageFont
H = os.path.dirname(os.path.abspath(__file__)); G = os.path.normpath(os.path.join(H, "..", "..", "..", "docs", "galeria")); N, T = os.path.join(G, "gremio_nuevo"), os.path.join(H, "salida", "tiras")
f = lambda s, b=True: ImageFont.truetype("C:/Windows/Fonts/" + ("georgiab.ttf" if b else "georgia.ttf"), s)
BG, INK = (34, 26, 20), (236, 214, 170)


def stack(rows, out, title, w=2000):
    """rows: list of (caption, [images]); every row is `w` wide."""
    ims = []
    for cap, paths in rows:
        q = [Image.open(p).convert("RGB") for p in paths]; a = sum(i.width / i.height for i in q); h = round((w - 8 * (len(q) - 1)) / a); r = Image.new("RGB", (w, h + 46), BG); ImageDraw.Draw(r).text((16, 8), cap, font=f(25, False), fill=INK); x = 0
        for i in q: i = i.resize((round(h * i.width / i.height), h), Image.LANCZOS); r.paste(i, (x, 46)); x += i.width + 8
        ims.append(r)
    W = Image.new("RGB", (w, 74 + sum(i.height + 6 for i in ims)), BG); ImageDraw.Draw(W).text((16, 16), title, font=f(38), fill=INK); y = 74
    for i in ims: W.paste(i, (0, y)); y += i.height + 6
    W.save(os.path.join(N, out), quality=91)


t = lambda n: os.path.join(T, n + ".jpg"); n = lambda k: os.path.join(N, k + ".jpg"); e = lambda k: os.path.join(G, "estilo", k + ".jpg")
import sys
if "salon" not in sys.argv: stack([("Mesa (0,75 m), silla de frente y de atrás, banco (0,45 m), mesita y sillón del Jefe, con una persona de 1,80 m", [t("a")]), ("Mostrador, 5,8 m: lado del público", [t("b")]), ("Mostrador: lado de la recepcionista", [t("b2")]), ("Tablón de misiones, archivo de contratos y armero", [t("c")]), ("Barril, caja, buzón, lámpara de rueda, farol de pared, separador de fila y mapa", [t("d")]), ("Escritorio del Jefe, de frente y del lado del sillón", [t("e")])], "muebles.jpg", "Muebles nuevos de cerca")
if True: stack([("Desde la puerta · izquierda: hoy, en Unity · derecha: ejemplo, en Blender", [e("salon_desde_la_puerta"), n("puerta_juego")]), ("Desde el mostrador · izquierda: hoy, en Unity · derecha: ejemplo, en Blender", [e("salon_High_ahora"), n("mostrador_juego")])], "comparacion_salon.jpg", "El mismo punto de vista, hoy y el ejemplo", 2600)
if "salon" not in sys.argv: stack([("De a pares: hoy y nuevo. Mesa, silla y banco", [t("v1")]), ("Barril, estantería y sillón del Jefe", [t("v2")]), ("Mostrador de hoy", [t("v3")]), ("Mostrador nuevo", [t("b")])], "comparacion_muebles.jpg", "Muebles de hoy y nuevos con la misma luz y el mismo programa (Blender)")
