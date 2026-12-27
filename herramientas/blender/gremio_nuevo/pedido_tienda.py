"""Sketch of a hand-to-hand sale: the client asks, the Master looks in the storeroom.   python -B pedido_tienda.py   -> docs/galeria/gremio_nuevo/tienda_pedido.jpg"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT
from menu_tienda import ICONS, INK, SOFT, PAPER, CARD, LINE, GOLD, RED, GREEN
W = Image.new("RGB", (1840, 1000), PAPER); d = ImageDraw.Draw(W)
T = lambda x, y, t, s, c=INK, a="la": d.multiline_text((x, y), t, font=F(s), fill=c, anchor=a, spacing=8)
def card(x, y, w, h, title, c=LINE): d.rounded_rectangle([x, y, x + w, y + h], 14, fill=CARD, outline=c, width=4); T(x + 22, y + 16, title, 30)
def button(x, y, w, t, on=True): d.rounded_rectangle([x, y, x + w, y + 54], 8, fill=GOLD if on else (226, 212, 180), outline=LINE, width=2); d.text((x + w // 2, y + 27), t, font=F(23), fill=INK, anchor="mm")
def arrow(a, b, c): d.line([a, b], fill=c, width=7); s = 1 if b[0] > a[0] else -1; d.polygon([(b[0] + 18 * s, b[1]), (b[0], b[1] - 14), (b[0], b[1] + 14)] if a[1] == b[1] else [(b[0], b[1] + 18), (b[0] - 14, b[1]), (b[0] + 14, b[1])], fill=c)
def icon(n, x, y, s=92): q = Image.open(os.path.join(ICONS, n + ".png")).convert("RGBA").resize((s, s), Image.LANCZOS); W.paste(q, (x, y), q)
T(40, 24, "Venta mano a mano: el cliente pregunta y vos buscás en el almacén", 42)
card(40, 110, 540, 370, "1. Pregunta"); T(62, 166, "Mira la tienda, no ve lo suyo y pregunta:", 23, SOFT); d.rounded_rectangle([62, 206, 558, 290], 12, fill=(255, 251, 238), outline=LINE, width=2); T(80, 217, "Yuki (maga): «Hola, ¿tenés\nuna armadura de tela?»", 25)
button(62, 318, 236, "Sí, esperá"); button(322, 318, 236, "No tengo"); T(62, 392, "No dice si hay o no en el almacén:\ntenés que acordarte o ir a mirar.", 22, SOFT)
card(650, 110, 540, 370, "2. Vas al almacén"); T(676, 184, "Peto de tela · Poco común\nJuego de maga, calidad buena", 27); button(676, 318, 488, "Agarrar"); T(676, 392, "Caminás hasta el cuarto de atrás y\nagarrás la pieza. El cliente espera.", 22, SOFT)
card(1260, 110, 540, 370, "3. Se la mostrás"); T(1282, 172, "Precio puesto: 1p 20c", 28); T(1282, 214, "Yuki tiene: 1p 65c", 28, GREEN); T(1282, 262, "Ella decide si la compra.", 24, SOFT); button(1282, 318, 236, "Ofrecer"); button(1542, 318, 236, "Guardarla"); T(1282, 392, "Podés mostrarle otra pieza si esta\nno le gusta o no le alcanza.", 22, SOFT)
arrow((586, 340), (624, 340), GREEN); arrow((1196, 340), (1234, 340), GREEN); arrow((440, 486), (440, 540), RED); arrow((1400, 486), (1400, 540), GREEN); arrow((1660, 486), (1660, 540), RED)
card(40, 570, 820, 220, "Si no tenés"); T(62, 626, "Lo decide el cliente, según lo que necesita y su plata:\n· pide otra cosa («¿y un bastón?»)\n· compra algo de lo que está a la vista\n· no compra nada y se va", 25)
card(1260, 570, 270, 220, "Compra", GREEN); T(1282, 628, "Paga, se la pone\ny queda contento.", 25); card(1550, 570, 250, 220, "No compra", RED); T(1572, 628, "La pieza vuelve\nal almacén.", 25)
card(40, 820, 1760, 145, "Quién vende qué"); T(62, 872, "Recepcionista: solo lo que está puesto en la tienda.     Vos: la tienda y además todo el almacén.\nCon jugadores online es igual: preguntan, vos contestás sí o no, y ellos deciden.", 25)
W.save(os.path.join(OUT, "tienda_pedido.jpg"), quality=93)
