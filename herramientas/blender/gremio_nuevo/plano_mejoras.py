"""Plan of the guild without the Boss's bedroom, and the storeroom's three sizes.   python -B plano_mejoras.py  -> docs/galeria/gremio_nuevo/plano_mejoras.jpg"""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT
S = 21; X0, X1, Y0, Y1 = -23, 22, -5, 25; PW, PH = (X1 - X0) * S, (Y1 - Y0) * S; INK, SOFT = (62, 42, 28), (128, 104, 78)
W = Image.new("RGB", (2 * PW + 110, PH + 410), (242, 232, 212)); d = ImageDraw.Draw(W); T = lambda x, y, t, s, c=INK, a="la": d.multiline_text((x, y), t, font=F(s), fill=c, anchor=a, spacing=6, align="center" if a == "mm" else "left")
T(36, 20, "Dos salas iguales, a ras de la recepción", 40)
ROOMS = [("Recepción\n18 × 18 m", -9, -4, 9, 14, (214, 184, 140)), ("Sala de clase\n8 × 8 m", -17, -4, -9, 4, (226, 210, 178))]
for k, ox in enumerate((36, PW + 74)):
    px = lambda x, y: (ox + (x - X0) * S, 128 + (Y1 - y) * S); T(ox, 82, ("Hoy", "Propuesta")[k], 32)
    d.rectangle([ox, 128, ox + PW, 128 + PH], fill=(224, 226, 200), outline=INK, width=3)
    def room(t, x0, y0, x1, y1, c, s=22, line=INK, at=None): d.rectangle([*px(x0, y1), *px(x1, y0)], fill=c, outline=line, width=5); d.multiline_text(at and px(*at) or px((x0 + x1) / 2, (y0 + y1) / 2), t, font=F(s), fill=INK, anchor="mm", align="center", spacing=4)
    room(*ROOMS[0])
    if k == 0: room(*ROOMS[1]); room("Oficina\n12 × 10 m", 9, -4, 21, 6, (200, 206, 224)); room("Habitación\n12 × 6 m, una cama", 9, 6, 21, 12, (232, 176, 160), line=(190, 56, 44)); room("Almacén\n7 × 5 m", -4, 14, 3, 19, (206, 188, 150))
    else:
        room("Sala de clase\n12 × 9 m", 9, 5, 21, 14, (196, 222, 236)); a, b = px(-21, 14), px(-9, -4); d.rectangle([*a, *b], fill=(206, 226, 196))
        for q in range(a[0], b[0], 26): [d.line([(q, y_), (min(q + 14, b[0]), y_)], fill=(70, 120, 60), width=5) for y_ in (a[1], b[1])]
        for q in range(a[1], b[1], 26): d.line([(a[0], q), (a[0], min(q + 14, b[1]))], fill=(70, 120, 60), width=5)
        d.multiline_text(px(-15, 5), "AMPLIACIÓN\n12 × 18 m\nla elige el Jefe:\ncomedor,\nsala social,\ntaberna...", font=F(23), fill=(50, 92, 44), anchor="mm", align="center", spacing=6)
        room("SALA DEL\nGOBERNADOR\n12 × 9 m\ntecho más alto", 9, -4, 21, 5, (150, 176, 226), 21)
        for t, x0, y1, c, ty in (("Nivel 3 · 9 × 10 m", -6, 24, (238, 224, 190), 22.5), ("Nivel 2 · 9 × 7 m", -6, 21, (224, 204, 162), 20), ("Nivel 1\n7 × 5 m", -4, 19, (206, 188, 150), 16.6)): room(t, x0, 14, 3, y1, c, 20, at=(-1.5 if x0 < -4 else -.5, ty))
    for x, y in ((9, .5), (-.5, 14)) + (((15, 6), (-9, -.5)) if k == 0 else ((9, 9.5),)): a = px(x, y); d.ellipse([a[0] - 9, a[1] - 9, a[0] + 9, a[1] + 9], fill=(120, 70, 36), outline=INK, width=2)
y = 128 + PH + 24; cols = (36, 330, 560, 800, 1040, 1300); head = ("Almacén", "Rango", "Recursos", "Armas", "Armaduras", "Lugar para (estimado)")
rows = (("Nivel 1 · 7 × 5 m", "F", "150", "40", "40", "2 estantes, 1 armero, 3 percheros"), ("Nivel 2 · 9 × 7 m", "E", "300", "60", "60", "4 estantes, 2 armeros, 4 percheros"), ("Nivel 3 · 9 × 10 m", "C", "500", "100", "100", "6 estantes, 3 armeros, 8 percheros"))
d.rectangle([24, y - 10, W.width - 24, y + 210], fill=(250, 241, 219), outline=(150, 116, 74), width=3)
for i, r in enumerate((head,) + rows): [T(x, y + i * 50, t, 27, SOFT if i == 0 else INK) for x, t in zip(cols, r)]
T(36, y + 222, "Cupo del cuarto vacío; cada mueble suma aparte. Los puntos marrones son puertas.", 24, SOFT)
W.save(os.path.join(OUT, "plano_mejoras.jpg"), quality=93); print(W.size)
P = [os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "final", f"sala{n}", "sala.jpg") for n in (1, 2, 3)]   # the hall's three levels, one under the other
if all(map(os.path.exists, P)):
    w, h = 1400, 788; W = Image.new("RGB", (w, 3 * (h + 58)), (24, 22, 26)); d = ImageDraw.Draw(W)
    for i, (p, t) in enumerate(zip(P, ("Nivel 1 · rango F · despacho", "Nivel 2 · rango D · salón", "Nivel 3 · rango B · sala del gobernador"))): d.text((20, i * (h + 58) + 8), t, font=F(33), fill=(245, 236, 220)); W.paste(Image.open(p).convert("RGB").resize((w, h), Image.LANCZOS), (0, i * (h + 58) + 58))
    W.save(os.path.join(OUT, "sala_niveles.jpg"), quality=91)
