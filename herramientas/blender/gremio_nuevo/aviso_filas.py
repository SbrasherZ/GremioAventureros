"""Sketch of the warning while placing the counter.   python -B aviso_filas.py   -> docs/galeria/gremio_nuevo/mostrador_aviso.jpg"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT
INK, OK, BAD, WOOD, GREY = (62, 42, 28), (90, 160, 214), (206, 56, 44), (176, 122, 72), (150, 130, 108)
W = Image.new("RGB", (1560, 850), (242, 232, 212)); d = ImageDraw.Draw(W); d.text((40, 22), "Al colocar el mostrador", font=F(42), fill=INK)
for ox, title, px, block, msg, c in ((40, "Bien: las dos filas libres", 640, None, "2 de 2 filas libres", OK), (800, "Una fila choca con el pilar", 260, 0, "Fila 1 tapada por un pilar.\nCorré el mostrador un poco o\ncolocalo igual: esa fila no se usa.", BAD)):
    d.text((ox, 92), title, font=F(32), fill=c if block is not None else INK); d.rectangle([ox, 140, ox + 720, 660], fill=(232, 216, 186), outline=INK, width=3); d.rectangle([ox + 120, 180, ox + 600, 250], fill=WOOD, outline=INK, width=3); d.text((ox + 360, 215), "MOSTRADOR", font=F(26), fill=(255, 246, 226), anchor="mm")
    for i, x in enumerate((230, 490)):
        q = BAD if i == block else OK; d.rounded_rectangle([ox + x - 50, 275, ox + x + 50, 640], 14, fill=tuple((a + 2 * b) // 3 for a, b in zip(q, (232, 216, 186))), outline=q, width=5)
        for k in range(4): d.ellipse([ox + x - 30, 292 + k * 86, ox + x + 30, 352 + k * 86], fill=q, outline=INK, width=2)
    d.rectangle([ox + px - 42, 430, ox + px + 42, 514], fill=GREY, outline=BAD if block is not None else INK, width=6 if block is not None else 3); d.text((ox + px, 472), "pilar", font=F(22), fill=(255, 255, 255), anchor="mm")
    d.rounded_rectangle([ox, 680, ox + 720, 826], 12, fill=(250, 241, 219), outline=c, width=4); d.multiline_text((ox + 24, 696), msg, font=F(28), fill=c if block is not None else INK, spacing=6)
W.save(os.path.join(OUT, "mostrador_aviso.jpg"), quality=93)
