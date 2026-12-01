"""Painted mockup over the real aerial capture: every item is placed in world metres and projected with the capture's own camera."""
import math
import random

import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageFont

R = 'E:/GremioAventureros/'
base = Image.open(R + 'docs/galeria/difusion/5_ciudad_que_crece.jpg').convert('RGB')
W, H = base.size
F = H / 2 / math.tan(math.radians(30))
CAM = np.array([0., 160., -120.])
fw = np.array([0., 0., -20.]) - CAM
fw /= np.linalg.norm(fw)
right = np.cross([0, 1, 0], fw)
right /= np.linalg.norm(right)
up = np.cross(fw, right)
px = np.asarray(base).astype(int)


def proj(x, z, y=0.):
    d = np.array([x, y, z]) - CAM
    k = d @ fw
    return W / 2 + F * (d @ right) / k, H / 2 - F * (d @ up) / k, F / k


def kind(x, z):
    u, v, _ = proj(x, z)
    u, v = int(u), int(v)
    if not (3 <= u < W - 3 and 3 <= v < H - 3):
        return None
    r, g, b = px[v - 1:v + 2, u - 1:u + 2].reshape(-1, 3).mean(0)
    if math.hypot(x, z) < 45:
        return 'plaza' if abs(r - g) < 14 and abs(g - b) < 22 and r > 105 else 'edificio'
    if g > r - 9 and g > b + 20 and g > 48:
        return 'pasto'
    if r > g + 22 and r > b + 30 and r > 95:
        return 'camino'
    if r > 112 and g > 100 and abs(r - g) < 34:
        return 'pasto'  # the plots' thin stone border
    return 'otro'


def near(x, z, what, rad):
    return any(kind(x + rad * math.cos(a), z + rad * math.sin(a)) == what for a in np.arange(0, 6.28, 0.785))


def clear(x, z, rad, ok='pasto'):
    return kind(x, z) == ok and all(kind(x + rad * math.cos(a), z + rad * math.sin(a)) in (ok,) for a in np.arange(0, 6.28, 0.785))


rng = random.Random(7)
img = base.copy()
d = ImageDraw.Draw(img, 'RGBA')
items = []  # (z, function), far first


def blob(u, v, r, c, a=255):
    d.ellipse([u - r, v - r, u + r, v + r], fill=(*c, a))


def vary(c, n=14):
    k = rng.randint(-n, n)
    return tuple(max(0, min(255, x + k)) for x in c)


def tree(x, z, h=7., tint=(74, 112, 44)):
    u, v, s = proj(x, z)
    tu, tv, _ = proj(x, z, h * .62)
    d.line([(u, v), (tu, tv)], fill=(92, 66, 44, 255), width=max(1, int(s * .35)))
    r = h * .34 * s
    for i in range(16):
        a, q = rng.random() * 6.28, math.sqrt(rng.random())
        bx, by = tu + math.cos(a) * q * r * .75, tv + math.sin(a) * q * r * .62
        lift = (tv - by) / r
        c = vary(tuple(int(t + 26 * lift) for t in tint), 9)
        blob(bx, by, r * rng.uniform(.34, .5), c)


def bush(x, z, r=.8, tint=(66, 104, 40)):
    u, v, s = proj(x, z)
    for _ in range(5):
        blob(u + rng.uniform(-.6, .6) * r * s, v - rng.uniform(.1, .9) * r * s, r * s * rng.uniform(.4, .6), vary(tint))


FLOWERS = [(226, 196, 60), (214, 96, 92), (150, 112, 196), (240, 236, 226), (232, 140, 60)]


def flowers(x, z, c, n=9, rad=1.6):
    for _ in range(n):
        a, q = rng.random() * 6.28, math.sqrt(rng.random()) * rad
        u, v, s = proj(x + math.cos(a) * q, z + math.sin(a) * q, .3)
        blob(u, v, max(1., s * .16), vary(c))


def poly(pts, c, y=0.):
    d.polygon([proj(x, z, y)[:2] for x, z in pts], fill=c)


def box(x, z, w, dp, h, c, top=None, ang=0.):
    ca, sa = math.cos(ang), math.sin(ang)
    P = [(x + ca * a - sa * b, z + sa * a + ca * b) for a, b in ((-w / 2, -dp / 2), (w / 2, -dp / 2), (w / 2, dp / 2), (-w / 2, dp / 2))]
    for i in range(4):
        q = [P[i], P[(i + 1) % 4]]
        d.polygon([proj(*q[0])[:2], proj(*q[1])[:2], proj(*q[1], h)[:2], proj(*q[0], h)[:2]], fill=(*[int(t * .8) for t in c], 255))
    poly(P, (*(top or c), 255), h)


def stall(x, z, c, ang=0.):
    box(x, z, 3.4, 2.2, 1.0, (122, 88, 58), ang=ang)
    ca, sa = math.cos(ang), math.sin(ang)
    for i in range(6):
        a0, a1 = -1.9 + i * 3.8 / 6, -1.9 + (i + 1) * 3.8 / 6
        pts = [(x + ca * a - sa * b, z + sa * a + ca * b) for a, b in ((a0, -1.5), (a1, -1.5), (a1, 1.5), (a0, 1.5))]
        poly(pts, (*(c if i % 2 else (236, 228, 210)), 255), 2.4)


def pole_banner(x, z, c=(178, 52, 52)):
    u, v, s = proj(x, z)
    tu, tv, _ = proj(x, z, 5.6)
    d.line([(u, v), (tu, tv)], fill=(72, 52, 38, 255), width=max(1, int(s * .22)))
    w, h = s * 1.1, (v - tv) * .5
    d.polygon([(tu, tv), (tu + w, tv), (tu + w, tv + h), (tu + w / 2, tv + h * .8), (tu, tv + h)], fill=(*c, 255))
    blob(tu + w / 2, tv + h * .4, s * .25, (236, 204, 120))


def lantern(x, z):
    u, v, s = proj(x, z)
    tu, tv, _ = proj(x, z, 3.1)
    d.line([(u, v), (tu, tv)], fill=(60, 46, 36, 255), width=max(1, int(s * .18)))
    blob(tu, tv, s * .34, (255, 214, 130))


# ---- ground first -----------------------------------------------------------------------------------------------
# worn verges: earth and tufts break the straight edge of every road
soft = Image.new('RGBA', (W, H), (0, 0, 0, 0))
sd = ImageDraw.Draw(soft)
pts = [(x, z) for x in np.arange(-190, 190, 2.6) for z in np.arange(-104, 190, 2.4)]
grid = {}
for x, z in pts:
    grid[(x, z)] = kind(x, z)
for (x, z), k in grid.items():
    if k in ('camino', 'pasto') and near(x, z, 'pasto' if k == 'camino' else 'camino', 1.5):
        jx, jz = x + rng.uniform(-1, 1), z + rng.uniform(-1, 1)
        u, v, s = proj(jx, jz)
        c = (104, 112, 52) if k == 'camino' else (142, 104, 68)
        sd.ellipse([u - s * rng.uniform(.6, 1.5), v - s * .6, u + s * rng.uniform(.6, 1.5), v + s * .6], fill=(*vary(c), 120))
    elif k == 'pasto' and rng.random() < .5:  # the meadow changes tone
        u, v, s = proj(x, z)
        n = math.sin(x * .05 + 1.3) * math.cos(z * .06) + .6 * math.sin(x * .11 - z * .09)
        c = (118, 128, 58) if n > .45 else (60, 96, 40) if n < -.4 else None
        if c:
            sd.ellipse([u - s * 2.4, v - s * 1.6, u + s * 2.4, v + s * 1.6], fill=(*c, 42))
# crops and orchards soil in some free plots beyond the first band
soft = soft.filter(ImageFilter.GaussianBlur(2.2))
img.paste(soft, (0, 0), soft)

# crop fields where a whole square of grass is free
fields = []
for x in np.arange(-176, 176, 14.):
    for z in np.arange(-92, 176, 14.):
        r = math.hypot(x, z)
        if r > 74 and clear(x, z, 8.2) and clear(x, z, 4.) and rng.random() < .8:
            k = math.sin(x * .031 + 2) * math.cos(z * .029)
            fields.append((x, z, math.atan2(z, x), 'trigo' if k > .3 else 'frutal' if k < -.35 else rng.choice(['huerta', 'pastura', 'pastura', 'flores', 'trigo'])))
for x, z, a, what in fields:
    ca, sa = math.cos(a), math.sin(a)

    def at(p, q):
        return x + ca * p - sa * q, z + sa * p + ca * q
    if what in ('trigo', 'huerta'):
        c0, c1 = ((168, 148, 76), (150, 130, 64)) if what == 'trigo' else ((88, 66, 44), (74, 118, 48))
        for i, p in enumerate(np.arange(-5.4, 5.4, .9)):
            poly([at(p, -5.4), at(p + .9, -5.4), at(p + .9, 5.4), at(p, 5.4)], (*vary(c1 if i % 2 else c0, 8), 225))
    if what == 'pastura':
        for _ in range(4):
            fx, fz = at(rng.uniform(-5, 5), rng.uniform(-5, 5))
            items.append((fz, lambda fx=fx, fz=fz: box(fx, fz, 1.5, 1.2, 1.1, (206, 172, 92), (222, 190, 112))))
        for _ in range(3):
            fx, fz = at(rng.uniform(-5, 5), rng.uniform(-5, 5))
            items.append((fz, lambda fx=fx, fz=fz: (box(fx, fz, 1.1, .6, .9, (238, 234, 222)), box(fx + .6, fz, .35, .35, 1., (66, 58, 52)))))
    if what == 'flores':
        for i, p in enumerate(np.arange(-5, 5, 1.6)):
            for q in np.arange(-5, 5, 1.1):
                fx, fz = at(p + rng.uniform(-.2, .2), q)
                items.append((fz, lambda fx=fx, fz=fz, c=FLOWERS[i % 5]: flowers(fx, fz, c, 5, .6)))
    if what == 'frutal':
        for p in (-4, 0, 4):
            for q in (-4, 0, 4):
                fx, fz = at(p, q)
                items.append((fz, lambda fx=fx, fz=fz: tree(fx, fz, 4.2, (92, 128, 52))))

# plaza: paving rings and spokes, and planters round the rim
for rad, w, c in ((44.2, 1.5, (126, 112, 98)), (30.5, .9, (150, 134, 116)), (37, .6, (138, 124, 110))):
    for a in np.arange(0, 6.283, .03):
        x, z = rad * math.cos(a), rad * math.sin(a)
        if kind(x, z) == 'plaza':
            poly([(math.cos(b) * q, math.sin(b) * q) for b, q in ((a, rad), (a + .034, rad), (a + .034, rad + w), (a, rad + w))], (*vary(c, 6), 150))
for a in np.arange(0, 6.283, math.pi / 8):
    for q in np.arange(27, 44, 1.0):
        x, z = math.cos(a) * q, math.sin(a) * q
        if kind(x, z) == 'plaza':
            n = (-math.sin(a) * .45, math.cos(a) * .45)
            poly([(x + n[0], z + n[1]), (x - n[0], z - n[1]), (x - n[0] + math.cos(a), z - n[1] + math.sin(a)), (x + n[0] + math.cos(a), z + n[1] + math.sin(a))], (128, 114, 100, 150))

# main avenue: a planted middle, flag poles and lanterns
for z in np.arange(-96, -52, 1.0):
    poly([(-1.3, z), (1.3, z), (1.3, z + 1.05), (-1.3, z + 1.05)], (*vary((96, 112, 52), 8), 255))
    for s in (-1.45, 1.45):
        poly([(s - .18, z), (s + .18, z), (s + .18, z + .8), (s - .18, z + .8)], (*vary((158, 150, 136), 10), 255))
for z in np.arange(-94, -53, 2.0):
    items.append((z, lambda z=z: (flowers(0, z, rng.choice(FLOWERS), 10, 1.0), bush(0, z + .9, .5))))
for z in np.arange(-92, -52, 9.):
    for s in (-1, 1):
        items.append((z, lambda z=z, s=s: pole_banner(s * 8.6, z)))
        items.append((z + 4, lambda z=z, s=s: lantern(s * 8.2, z + 4.5)))
        items.append((z + 3, lambda z=z, s=s: tree(s * 10.6, z + 4.5, 7.5, (84, 120, 48))))

# ---- standing things --------------------------------------------------------------------------------------------
for i, a in enumerate(np.arange(0, 6.283, math.pi / 18)):
    x, z = 42.6 * math.cos(a), 42.6 * math.sin(a)
    if kind(x, z) == 'plaza' and abs(x) > 7:
        if i % 2:
            items.append((z, lambda x=x, z=z: (box(x, z, 2., 2., .6, (132, 120, 104), (70, 96, 44)), tree(x, z, 5.4, (96, 130, 54)))))
        else:
            items.append((z, lambda x=x, z=z: (box(x, z, 2.6, 1., .5, (126, 92, 60), (70, 96, 44)), flowers(x, z, rng.choice(FLOWERS), 9, 1.))))
cols = [(184, 62, 58), (62, 104, 168), (214, 164, 62), (70, 136, 92)]
for i, (x, z) in enumerate(((-30, -18), (-25.5, -22), (-20.5, -25.5), (30, -18), (25.5, -22), (20.5, -25.5))):
    items.append((z, lambda x=x, z=z, i=i: stall(x, z, cols[i % 4], math.atan2(-z, -x) + math.pi / 2)))


def fountain(x, z):
    for rad, c, y in ((4.2, (146, 138, 124), .1), (3.6, (150, 142, 130), .7), (3.1, (92, 158, 188), .72)):
        poly([(x + math.cos(a) * rad, z + math.sin(a) * rad) for a in np.arange(0, 6.28, .2)], (*c, 255), y)
    box(x, z, .9, .9, 2.4, (160, 152, 138))
    u, v, s = proj(x, z, 2.6)
    for _ in range(16):
        blob(u + rng.uniform(-1, 1) * s, v + rng.uniform(-.2, 1.4) * s, s * .14, (214, 236, 244), 220)


items.append((-34, lambda: fountain(0, -33.5)))
for x, z in ((-34, 8), (34, 8), (-27, 22), (27, 22), (-16, -34), (16, -34)):
    items.append((z, lambda x=x, z=z: pole_banner(x, z)))
for x, z in ((-12, -30), (12, -30), (-36, -6), (36, -6), (-31, 16), (31, 16)):
    items.append((z, lambda x=x, z=z: lantern(x, z)))
for x, z in ((-14, -20), (13, -19), (-33, 0), (33, 2), (-22, -18), (23, -16)):
    items.append((z, lambda x=x, z=z: (box(x, z, 1.1, 1.1, 1.1, (128, 92, 58)), box(x + 1.4, z + .4, .9, .9, .9, (150, 112, 72)), box(x + .4, z - 1.3, 1., 1., .7, (116, 82, 52)))))

# roadside trees, bushes, flowers and wild groups
last = []
cand = [(x, z) for (x, z), k in grid.items() if k == 'pasto']
rng.shuffle(cand)
for x, z in cand:
    if math.hypot(x, z) < 49:
        continue
    road = near(x, z, 'camino', 4.4)
    build = near(x, z, 'otro', 2.2)
    if road and not build and not near(x, z, 'camino', 1.6) and abs(x) > 12:
        if all(math.hypot(x - a, z - b) > 7.2 for a, b in last):
            last.append((x, z))
            t = rng.choice([(78, 116, 46), (96, 126, 50), (66, 104, 48), (122, 128, 52)])
            items.append((z, lambda x=x, z=z, t=t: tree(x, z, rng.uniform(5., 7.4), t)))
        elif rng.random() < .22:
            items.append((z, lambda x=x, z=z: bush(x, z, rng.uniform(.5, .9))))
        elif rng.random() < .03:
            items.append((z, lambda x=x, z=z: flowers(x, z, rng.choice(FLOWERS), 8, 1.3)))
    elif not build:
        n = math.sin(x * .09) * math.cos(z * .08 + 1)
        if n > .72 and rng.random() < .3:
            items.append((z, lambda x=x, z=z: flowers(x, z, FLOWERS[int(abs(x * 3 + z)) % 5], 10, 2.)))
        elif n < -.5 and rng.random() < .05 and math.hypot(x, z) > 70:
            for _ in range(3):
                tx, tz = x + rng.uniform(-3, 3), z + rng.uniform(-3, 3)
                items.append((tz, lambda x=tx, z=tz: tree(x, z, rng.uniform(5., 9), vary((70, 104, 46)))))
        elif rng.random() < .04:
            items.append((z, lambda x=x, z=z: bush(x, z, rng.uniform(.5, 1.1))))
    else:  # foot of the houses and hedges
        if rng.random() < .16:
            items.append((z, lambda x=x, z=z: flowers(x, z, rng.choice(FLOWERS), 6, .9)))
        elif rng.random() < .12:
            items.append((z, lambda x=x, z=z: bush(x, z, .6)))
# outside: the woods come down to the last street
for _ in range(1500):
    a = rng.random() * 6.283
    q = rng.uniform(138, 250)
    x, z = math.cos(a) * q, math.sin(a) * q
    if kind(x, z) in ('pasto', 'otro') and math.sin(x * .03 + 2) * math.cos(z * .035) > -.45 and not near(x, z, 'camino', 4):
        items.append((z, lambda x=x, z=z: tree(x, z, rng.uniform(7, 12), rng.choice([(58, 92, 42), (72, 108, 46), (94, 116, 48)]))))

for _, f in sorted(items, key=lambda i: -i[0]):
    f()
img.save(R + 'docs/galeria/pueblo/propuesta_ambiente.jpg', quality=92)
# before and after
both = Image.new('RGB', (W, H * 2 + 12), (12, 16, 28))
both.paste(base, (0, 0))
both.paste(img, (0, H + 12))
f = ImageFont.truetype(R + 'Juego/Assets/Resources/Interfaz/texgyrepagella-regular.otf', 46)
b = ImageDraw.Draw(both)
for t, y in (('Hoy', 18), ('Propuesta (pintada encima)', H + 30)):
    b.rectangle([16, y - 6, 34 + b.textlength(t, font=f), y + 56], fill=(16, 24, 46))
    b.text((24, y), t, font=f, fill=(243, 212, 138))
both.resize((W * 3 // 4, (H * 2 + 12) * 3 // 4), 3).save(R + 'docs/galeria/pueblo/propuesta_ambiente_antes_despues.jpg', quality=90)
print(len(items), len(fields))
