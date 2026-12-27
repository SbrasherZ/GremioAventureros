"""Sketch of the shop's stock menu (a proposal, not the game's).   python -B menu_tienda.py   -> docs/galeria/gremio_nuevo/tienda_menu.jpg"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT
ICONS = os.path.abspath(os.path.join(OUT, "..", "..", "..", "Juego", "Assets", "Resources", "Iconos")); INK, SOFT, PAPER, CARD, LINE, GOLD, RED, GREEN = (62, 42, 28), (128, 104, 78), (241, 228, 197), (250, 241, 219), (150, 116, 74), (216, 178, 108), (176, 48, 36), (86, 132, 62)
W = Image.new("RGB", (1720, 1010), PAPER); d = ImageDraw.Draw(W); d.rectangle([6, 6, 1713, 1003], outline=LINE, width=4)
T = lambda x, y, t, s, c=INK, a="la": d.text((x, y), t, font=F(s), fill=c, anchor=a)
T(40, 26, "Tienda del gremio · nivel 1", 44); T(1680, 40, "10 de 10 casillas usadas", 30, SOFT, "ra"); T(40, 88, "Cada casilla guarda hasta 20 de un producto. Un arma o una armadura ocupa una casilla entera.", 26, SOFT)
SLOTS = [("Trigo", 5, 48, "trigo"), ("Madera", 20, 35, "madera_roble"), ("Piedra", 12, 20, "piedra"), ("Cantimplora", 8, 0, "cantimplora"), ("Pan", 20, 6, "pan"), ("Hierbas", 0, 0, "hierbas"), ("Hierro", 14, 9, "lingote_hierro"), ("Flechas", 20, 20, "flecha_madera"), ("Espada", 1, None, "arma_sword"), ("Peto", 1, None, "armadura_chest")]
for i, (name, n, store, icon) in enumerate(SLOTS):
    x, y = 40 + i % 5 * 330, 140 + i // 5 * 290; d.rounded_rectangle([x, y, x + 312, y + 270], 12, fill=CARD, outline=RED if n == 0 else LINE, width=4 if n == 0 else 3)
    p = next((q for q in (os.path.join(ICONS, icon + ".png"),) if os.path.exists(q)), None)
    if p: q = Image.open(p).convert("RGBA").resize((96, 96), Image.LANCZOS); W.paste(q, (x + 16, y + 16), q)
    else: d.rounded_rectangle([x + 16, y + 16, x + 112, y + 112], 10, fill=GOLD)
    T(x + 126, y + 22, name, 28)
    if store is None: T(x + 126, y + 62, "Pieza única", 24, SOFT); T(x + 16, y + 142, "1 / 1", 34); T(x + 16, y + 196, "Se vende y libera la casilla", 21, SOFT); continue
    T(x + 126, y + 58, f"{n} / 20", 36, RED if n == 0 else INK); d.rounded_rectangle([x + 16, y + 130, x + 296, y + 152], 8, fill=(222, 204, 166))
    if n: d.rounded_rectangle([x + 16, y + 130, x + 16 + 280 * n // 20, y + 152], 8, fill=GREEN if n > 5 else (206, 140, 44))
    T(x + 16, y + 166, f"En el almacén: {store}", 23, RED if store == 0 else SOFT); go = n < 20 and store; d.rounded_rectangle([x + 16, y + 206, x + 296, y + 252], 8, fill=GOLD if go else (226, 212, 180), outline=LINE, width=2)
    T(x + 156, y + 229, f"Rellenar (+{min(20 - n, store)})" if go else "Lleno" if n == 20 else "Falta en el almacén", 24, INK if go else SOFT, "mm")
y = 728
for i in range(10): x = 40 + i * 165; d.rounded_rectangle([x, y, x + 147, y + 92], 10, fill=(229, 214, 180), outline=(190, 166, 124), width=2); T(x + 73, y + 46, "nivel 2" if i < 5 else "nivel 3", 24, SOFT, "mm")
for x, w, t in ((40, 420, "Rellenar todo"), (480, 620, "La recepcionista rellena sola: sí"), (1120, 560, "Mejorar mostrador: 15 casillas")): d.rounded_rectangle([x, 850, x + w, 916], 10, fill=GOLD, outline=LINE, width=3); T(x + w // 2, 883, t, 28, INK, "mm")
T(40, 944, "Boceto. Lo que está en la tienda se descuenta del almacén; los clientes solo compran lo que hay en las casillas.", 26, SOFT)
W.save(os.path.join(OUT, "tienda_menu.jpg"), quality=93)
