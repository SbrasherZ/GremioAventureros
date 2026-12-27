"""Sketch of the layout: plan and section, from distribucion.py. System Python with Pillow."""
import math, os
from PIL import Image, ImageDraw, ImageFont
import distribucion as D

OUT = os.path.join(os.path.dirname(__file__), "..", "..", "..", "docs", "galeria", "gremio_nuevo", "boceto.jpg")
S = 52
W, H = 2060, 1190
INK, PAPER, WOOD, STONE = (62, 44, 30), (240, 228, 203), (176, 124, 74), (158, 150, 138)
img = Image.new("RGB", (W, H), PAPER); d = ImageDraw.Draw(img)
f = lambda s, b=False: ImageFont.truetype("C:/Windows/Fonts/" + ("georgiab.ttf" if b else "georgia.ttf"), s)
SIZE = {"mostrador": (5.8, .8), "tablon": (3.8, .16), "mesa_larga": (2.6, .85), "banco": (2.2, .32), "mesa": (1.8, .9), "estanteria": (1.6, .38),
        "armero": (1.6, .4), "sillon_hogar": (.72, .7), "mesita": (.6, .6), "buzon": (.45, .35), "mapa": (1.6, .06), "silla": (.46, .46)}
px = lambda x, y: (70 + (x + 9.3) * S, 110 + (14.3 - y) * S)


def rect(x, y, w, h, turn, fill, wd=2):
    a = math.radians(turn); c, s = math.cos(a), math.sin(a)
    d.polygon([px(x + u * c - v * s, y + u * s + v * c) for u, v in ((-w/2, -h/2), (w/2, -h/2), (w/2, h/2), (-w/2, h/2))], fill=fill, outline=INK, width=wd)


d.text((70, 28), "Salón del gremio, de cero: distribución (planta 18 × 18 m, la misma del juego)", font=f(30, True), fill=INK)
rect(0, 5, 18.5, 18.5, 0, (120, 104, 88)); rect(0, 5, 17.5, 17.5, 0, (222, 200, 164))
for x in [i for i in range(-8, 9)]: d.line([px(x, D.IY0), px(x, D.IY1)], fill=(210, 186, 148))
rect(-0.5, 3.6, 2.0, 11.2, 0, (92, 108, 148))
rect(-0.5, -3.1, 3, 1.3, 0, STONE); rect(-7.65, 9, 2.2, 3.0, 0, STONE); rect(-8.55, 9, .8, 3.0, 0, (120, 112, 104))
for side, mods in D.WALLS.items():
    for a, b, k in mods:
        m = (a + b) / 2; col = {"ventana": (170, 208, 228), "puerta": WOOD, "porton": WOOD, "entrada": WOOD}.get(k)
        if not col: continue
        L = {"ventana": 1.3, "puerta": 1.2, "porton": 1.8, "entrada": 3.0}[k]
        if side in ("sur", "norte"): rect(m, D.Y0 if side == "sur" else D.Y1, L, .5, 0, col)
        else: rect(D.X0 if side == "oeste" else D.X1, m, .5, L, 0, col)
for n, x, y, t in D.FURNITURE + D.chairs():
    if n == "barril":
        c = px(x, y); r = .33 * S; d.ellipse([c[0]-r, c[1]-r, c[0]+r, c[1]+r], fill=WOOD, outline=INK, width=2); continue
    if n in ("tablon", "mapa"): x -= .08
    w, h = SIZE[n]; rect(x, y, w, h, t, WOOD)
    if n in ("silla", "sillon_hogar"):  # the back, on the far side of where the sitter looks
        fx, fy = D.facing(t); rect(x - fx * (h/2 - .04), y - fy * (h/2 - .04), w, .1, t, INK, 1)
for x in D.TRUSS_X:
    a, b = px(x, D.IY0), px(x, D.IY1)
    for i in range(0, 44, 2):
        t0, t1 = i/44, (i+1)/44; d.line([(a[0], a[1]+(b[1]-a[1])*t0), (a[0], a[1]+(b[1]-a[1])*t1)], fill=(150, 90, 50), width=2)
    for y in D.POST_Y: rect(x, y, .56, .56, 0, (110, 72, 42), 3)
for x, y in ((0.7, 10.2), (0.7, 9.3), (-6.7, 6.0), (7.2, 7.2), (-1.0, 12.9), (-.5, -1.6)):
    c = px(x, y); d.ellipse([c[0]-11, c[1]-11, c[0]+11, c[1]+11], fill=(178, 62, 52), outline=INK, width=2)
for k, name, x, y, _ in D.ZONES:
    c = px(x, y); d.ellipse([c[0]-21, c[1]-21, c[0]+21, c[1]+21], fill=(250, 240, 214), outline=INK, width=3)
    d.text(c, k, font=f(26, True), fill=INK, anchor="mm")

# section across the trusses
ox, oz, s = 1110, 560, 48
q = lambda y, z: (ox + (y + 4.3) * s, oz - z * s)
d.text((1110, 112), "Corte: cómo se sostiene el techo", font=f(26, True), fill=INK)
d.line([q(-4.6, 0), q(14.6, 0)], fill=INK, width=4)
for y in (-4, 14):
    d.rectangle([*q(y-.25, 4.4), *q(y+.25, 0)], fill=(232, 220, 196), outline=INK, width=2); d.rectangle([*q(y-.3, 1.2), *q(y+.3, 0)], fill=STONE, outline=INK, width=2)
B = (128, 84, 50)
bar = lambda p, r, w: d.line([q(*p), q(*r)], fill=B, width=int(w * s))
bar((-4.5, 4.2), (5, 7.36), .25); bar((14.5, 4.2), (5, 7.36), .25)
bar((1, 4.75), (9, 4.75), .3); bar((-3.8, 4.0), (1, 4.0), .24); bar((9, 4.0), (13.8, 4.0), .24); bar((5, 4.8), (5, 7.3), .24)
bar((5, 5.1), (2.6, 6.45), .16); bar((5, 5.1), (7.4, 6.45), .16)
for y, sg in ((1, 1), (9, -1)):
    bar((y, .4), (y, 5.9), .34); d.rectangle([*q(y-.3, .45), *q(y+.3, 0)], fill=STONE, outline=INK, width=2)
    d.line([q(y + sg*1.5*(1-math.cos(t*math.pi/20)), 3.2 + 1.4*math.sin(t*math.pi/20)) for t in range(11)], fill=B, width=8)
for y in (3.4, 6.2, 11.6): # figures 1.8 m
    a = q(y-.2, 1.5); b = q(y+.2, 0); d.rounded_rectangle([*a, *b], 8, fill=(178, 62, 52)); c = q(y, 1.66); d.ellipse([c[0]-7, c[1]-7, c[0]+7, c[1]+7], fill=(178, 62, 52))
d.text((1110, 584), "Cuatro pilares sobre basas de piedra llevan las vigas; nada cuelga del aire. Cumbrera 7,4 m, paredes 4,4 m.", font=f(17), fill=INK)
y = 636
for k, name, _, _, t in D.ZONES:
    d.text((1110, y), f"{k} · {name}", font=f(22, True), fill=INK)
    words, line, yy = t.split(), "", y + 28
    for w in words + [None]:
        if w is None or d.textlength(line + " " + w, font=f(19)) > 860:
            d.text((1130, yy), line, font=f(19), fill=INK); yy += 24; line = w or ""
        else: line = (line + " " + w).strip()
    y = yy + 8
d.text((70, H - 60), "Puntos rojos: personas de 1,8 m. Trazo negro en las sillas: el respaldo, siempre del lado de afuera de la mesa.\nMismas paredes, puertas y lugar del mostrador, tablón y chimenea que hoy: podría entrar al juego sin rehacer el plano.", font=f(18), fill=INK)
img.save(OUT, quality=92)
