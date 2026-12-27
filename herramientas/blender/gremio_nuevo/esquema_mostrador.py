"""Plans of the counter's three levels with their queues.   python -B esquema_mostrador.py   -> docs/galeria/gremio_nuevo/mostrador_esquema.jpg
Joins too the three renders (salida/final/n<level>/filas.jpg) in mostrador_niveles.jpg when they exist."""
import os
from PIL import Image, ImageDraw
from hoja_estilos import F, OUT, HERE
import distribucion as D
S = 74; X0, X1, Y0, Y1 = -5.9, 5.0, 7.0, 13.5; PW, PH = int((X1 - X0) * S), int((Y1 - Y0) * S); INK = (62, 42, 28); WOOD, SHOP, GREY = (176, 122, 72), (206, 158, 92), (150, 130, 108); BLUE, GREEN, STAFF = (90, 160, 214), (140, 190, 110), (226, 140, 70)
RANK = {1: "Nivel 1 · rango F · 1 fila", 2: "Nivel 2 · rango E · 2 filas", 3: "Nivel 3 · rango C · 3 filas"}
W = Image.new("RGB", (3 * PW + 4 * 30, PH + 190), (242, 232, 212)); d = ImageDraw.Draw(W); cy = D.COUNTER[1]
d.text((30, 18), "El mostrador crece: una fila de misiones más por nivel, la tienda siempre al costado", font=F(42), fill=INK)
for n in (1, 2, 3):
    ox = 30 + (n - 1) * (PW + 30); px = lambda x, y: (ox + int((x - X0) * S), 130 + int((Y1 - y) * S)); shop = {1: 2, 2: 2, 3: 3}[n]; L = .16 + D.BAY * (2 * n + shop); cx = D.place(n); split = cx + L/2 - .08 - D.BAY * shop; ls = [cx + l for l in D.lanes(n)]
    box = lambda x0, y0, x1, y1, c: d.rectangle([*px(x0, y1), *px(x1, y0)], fill=c, outline=INK, width=3)
    def dot(x, y, c): a = px(x, y); q = int(D.BODY * S); d.ellipse([a[0] - q, a[1] - q, a[0] + q, a[1] + q], fill=c, outline=INK, width=3)
    text = lambda x, y, t, s, c=INK: d.text(px(x, y), t, font=F(s), fill=c, anchor="mm")
    d.text((ox, 84), RANK[n], font=F(32), fill=INK); d.rectangle([ox, 130, ox + PW, 130 + PH], outline=INK, width=3)
    for x in D.TRUSS_X: box(x - D.PILLAR, 9 - D.PILLAR, x + D.PILLAR, 9 + D.PILLAR, GREY)
    box(cx - L/2, cy - .4, split, cy + .4, WOOD); box(split, cy - .4, cx + L/2, cy + .4, SHOP); text((cx - L/2 + split) / 2, cy, "MISIONES", 25, (255, 246, 226)); text((split + cx + L/2) / 2, cy, "TIENDA", 25)
    for x in ls: dot(x, cy + .85, STAFF); [dot(x, cy - D.QUEUE_FIRST - k * D.QUEUE_STEP, GREEN if x == ls[-1] else BLUE) for k in range(4)]
    text(cx, 13.1, f"{L:.1f} m de largo".replace(".", ","), 25)
d.text((30, 130 + PH + 14), "Naranja: quien atiende. Azul: filas de misiones. Verde: compra y venta. Gris: pilares.", font=F(28), fill=INK)
W.save(os.path.join(OUT, "mostrador_esquema.jpg"), quality=92); print(W.size)
P = [os.path.join(HERE, "salida", "final", f"n{n}", "filas.jpg") for n in (1, 2, 3)]
if all(map(os.path.exists, P)):
    w, h = 1500, 790; W = Image.new("RGB", (w, 3 * (h + 62)), (24, 22, 26)); d = ImageDraw.Draw(W)
    for i, p in enumerate(P): d.text((22, i * (h + 62) + 8), RANK[i + 1], font=F(36), fill=(245, 236, 220)); W.paste(Image.open(p).convert("RGB").resize((w, 844), Image.LANCZOS).crop((0, 54, w, 844)), (0, i * (h + 62) + 62))
    W.save(os.path.join(OUT, "mostrador_niveles.jpg"), quality=91); print(W.size)
Q = [(os.path.join(HERE, "salida", "final", k, "puesto.jpg"), t) for k, t in (("n1", "Nivel 1 · 10 casillas"), ("poco", "Nivel 1 · casi vacía: hay que rellenar"), ("n2", "Nivel 2 · 15 casillas, con gradas arriba"), ("n3", "Nivel 3 · 20 casillas, tres estantes"))]
if all(os.path.exists(p) for p, _ in Q):
    w, h = 1000, 562; W = Image.new("RGB", (2 * w + 10, 2 * (h + 54)), (24, 22, 26)); d = ImageDraw.Draw(W)
    for i, (p, t) in enumerate(Q): x, y = i % 2 * (w + 10), i // 2 * (h + 54); d.text((x + 18, y + 7), t, font=F(30), fill=(245, 236, 220)); W.paste(Image.open(p).convert("RGB").resize((w, h), Image.LANCZOS), (x, y + 54))
    W.save(os.path.join(OUT, "tienda_niveles.jpg"), quality=91); print(W.size)
