"""Building of the sample hall as modules. Wall modules: pivot on the wall's middle line at the floor, inside to -Y, `w` metres wide."""
import math
from mathutils import Vector
from piezas import Piece, at, rot
import distribucion as D, texturas_forma as TF
cos, sin, pi = math.cos, math.sin, math.pi
HALF = D.THICK / 2
STONE_H, PLASTER_Y = 1.10, -HALF + .045       # stone skirting; the plaster stands back between the timbers
TIMBER_Y, TOP = -HALF - .015, D.WALL_TOP      # timbers' faces are 6 cm proud of the plaster


def masonry(p, x0, x1, z0, z1, y=-HALF - .045, depth=.12, mat="Piedra", hmin=.20, seed_tone=1.0):
    """Courses of dressed stones, broken joints, on a mortar bed. Their faces are at y."""
    r = p.rng; p.box(((x0 + x1) / 2, y + depth * .5 + .012, (z0 + z1) / 2), (x1 - x0, depth, z1 - z0), "Argamasa", 0, c=.002, hew=0)
    n = max(1, round((z1 - z0) / (hmin * 1.18))); hs = [r.uniform(.85, 1.2) for _ in range(n)]; k = (z1 - z0) / sum(hs); z = z0
    for row, h in enumerate(hs):
        h *= k; x = x0; first = True
        while x < x1 - 1e-4:
            w = r.uniform(.30, .62) * (.6 if first and row % 2 else 1); first = False
            if x1 - (x + w) < .20: w = x1 - x
            t = r.uniform(.88, 1.14); warm = r.random(); p.stone((x + w/2, y + .045 + r.uniform(0, .010), z + h/2), (w - .012, .09, h - .012), mat, c=.016, rough=.010, bulge=.006, tone=(t * (1.05 if warm < .3 else 1) * seed_tone, t * seed_tone, t * (.93 if warm < .3 else 1.02) * seed_tone)); x += w
        z += h


def frame(p, a, b, w, d=.13, mat="VigaOscura", y=None, **k):
    """A timber in the wall's plane from (x, z) to (x, z), `w` wide."""
    y = TIMBER_Y + d/2 if y is None else y; p.beam((a[0], y, a[1]), (b[0], y, b[1]), w, d, mat, up=(0, 1, 0), c=k.pop("c", .013), hew=k.pop("hew", .005), **k)


def curved(p, a, b, bow, w, d=.10, y=None):
    a, b = Vector((a[0], a[1])), Vector((b[0], b[1])); q = (b - a); nn = Vector((-q.y, q.x)).normalized(); y = TIMBER_Y + .008 + d/2 if y is None else y; N = 7
    pts = [a + q * (i / N) + nn * bow * (1 - (2 * i / N - 1) ** 2) for i in range(N + 1)]; p.sweep([(u.x, y, u.y) for u in pts], (w, d), "VigaOscura", up=(0, 1, 0), c=.011, hew=.004, seg=.3)


def wall(w, kind, seed=1):
    SH = .60 if kind == "tablon" else STONE_H  # the board starts lower than the skirting elsewhere
    p = Piece(f"Muro_{kind}_{w}m", seed); r = p.rng; h = w / 2; hole = {"ventana": (-.62, .62, 1.30, 2.85), "puerta": (-.60, .60, 0, 2.40), "porton": (-.90, .90, 0, 2.90), "entrada": (-1.38, 1.38, 0, 3.06)}.get(kind)
    p.label = "revoque"
    def plaster(x0, x1, z0, z1):
        if x1 - x0 < .01 or z1 - z0 < .01: return
        nx, nz = max(2, round((x1 - x0) / .22)), max(2, round((z1 - z0) / .22)); from mathutils import noise; o = Vector((seed * 3.1, 0, w)); q = lambda x, z: .008 * noise.noise(o + Vector((x * 1.7, 0, z * 1.7)))
        p.sheet(lambda u, v: (x0 + u * (x1 - x0), PLASTER_Y + q(x0 + u * (x1 - x0), z0 + v * (z1 - z0)), z0 + v * (z1 - z0)), nx, nz, "Revoque", thick=.02, vary=.02)
        p.box(((x0 + x1) / 2, .06, (z0 + z1) / 2), (x1 - x0, .36, z1 - z0), "Revoque", 0, c=.0005, hew=0, tone=.9)
    if hole:
        a, b, z0, z1 = hole
        for x0, x1 in ((-h, a), (b, h)): plaster(x0, x1, SH, TOP)
        plaster(a, b, z1, TOP)
        if z0 > SH: plaster(a, b, SH, z0)
    else: plaster(-h, h, SH, TOP)
    p.label = "zocalo"
    for x0, x1 in ([(-h, hole[0] - .13), (hole[1] + .13, h)] if hole and hole[2] == 0 else [(-h, h)]):
        if x1 - x0 < .02: continue
        masonry(p, x0, x1, 0, SH - .06); p.box(((x0 + x1) / 2, .06, SH / 2), (x1 - x0, .36, SH), "PiedraOscura", 0, c=.001, hew=0)
        k = max(1, round((x1 - x0) / .9)) # coping
        for i in range(k): p.stone((x0 + (x1 - x0) * (i + .5) / k, -HALF - .015, SH - .035), ((x1 - x0) / k - .006, .15, .07), "Piedra", c=.014, rough=.005, tone=1.08)
    p.label = "entramado"; sill, plate = SH + .075, TOP - .13
    for x0, x1 in ([(-h, hole[0] - .20), (hole[1] + .20, h)] if hole and hole[2] == 0 else [(-h, h)]):
        if x1 - x0 > .05: frame(p, (x0, sill), (x1, sill), .15, .14)
    frame(p, (-h, plate), (h, plate), .24, .17, c=.018)
    if kind == "ventana":
        a, b, z0, z1 = hole
        for s in (-1, 1): frame(p, (s * .73, sill + .06), (s * .73, plate - .11), .17, .14)
        frame(p, (-.66, z1 + .09), (.66, z1 + .09), .17, .14); frame(p, (-h + .10, 2.62), (-.80, 2.62), .12); frame(p, (.80, 2.62), (h - .10, 2.62), .12)
        for s in (-1, 1): curved(p, (s * (h - .12), 1.28), (s * .82, 2.54), s * .10, .12)
        window(p, a, b, z0, z1)
    elif kind in ("puerta", "porton", "entrada"):
        a, b, _, z1 = hole; jw = .20
        for s in (-1, 1): p.label = "marco"; p.box((s * (b + jw/2 - .005), -.02, z1 / 2), (jw, D.THICK + .12, z1), "VigaOscura", 2, c=.022, hew=.005, seg=.3)
        lw = b + jw + (.10 if w > 2 * b + .8 else .05); lw = min(lw, h - .005)
        p.box((0, -.02, z1 + .14), (2 * lw, D.THICK + .15, .28), "VigaOscura", 0, c=.026, hew=.006, seg=.3)
        for s in (-1, 1):
            for q in (-.05, .05): p.peg((s * (b + .10 + q), -.345, z1 + .14 + q), (0, -1, 0), .014)
            N = 6; R = .34 if kind != "puerta" else .20; p.sweep([(s * (b - R * (1 - cos(i / N * pi / 2))), -.02, z1 - R * (1 - sin(i / N * pi / 2))) for i in range(N + 1)], (.10, .30), "VigaOscura", up=(0, 1, 0), c=.012, hew=.003, seg=.2)
        p.label = "entramado"
        if z1 + .4 < plate:
            for s in (-1, 1): frame(p, (s * b * .62, z1 + .28), (s * b * .62, plate - .11), .14)
            if h - b > .6:
                for s in (-1, 1): curved(p, (s * (h - .12), 1.30), (s * (b + .26), 2.50), s * .08, .12); frame(p, (s * (b + .2), 2.62), (s * (h - .1), 2.62), .12)
        p.push(at(0, -.335, z1 + (.14 if kind == "puerta" else .16))); q = {"puerta": .19, "porton": .30, "entrada": .36}[kind]; p.prism([((a_ - .5) * q, (.5 - b_) * q * 1.2) for a_, b_ in TF.shield()][::-1], .03, "Escudo", c=.006, fit=True); p.pop()
        if kind != "entrada": leaf(p, b, z1 - .012, kind == "porton")
        else: big_leaves(p, b, z1 - .02)
        p.label = "umbral"; p.stone((0, -.02, -.018), (2 * b + .02, D.THICK + .10, .05), "Piedra", c=.012, rough=.002)
    elif kind == "tablon":
        for s in (-1, 1): frame(p, (s * 2.12, sill + .07), (s * 2.12, plate - .11), .18); curved(p, (s * (h - .12), 2.0), (s * 2.18, 2.92), s * .06, .11)
        frame(p, (-h + .10, 3.05), (h - .10, 3.05), .16)
        for x in (-1.06, 0, 1.06): frame(p, (x, 3.12), (x, plate - .11), .14)
    elif kind == "liso" and w >= 2:
        n = 2 if w >= 3 else 1; rail = 2.62; frame(p, (-h + .10, rail), (h - .10, rail), .14)
        for i in range(1, n):
            x = -h + w * i / n; frame(p, (x, sill + .07), (x, rail - .06), .15); frame(p, (x, rail + .06), (x, plate - .11), .15)
        for s in (-1, 1): curved(p, (s * (h - .12), 1.27), (s * (.10 if n == 2 else .02), 2.61), s * .13, .12); curved(p, (s * (h - .12), plate - .13), (s * (h - .75), rail + .005), s * .08, .11)
    return p


def window(p, a, b, z0, z1):
    """Splayed opening, stone sill, oak casement and diamond leading."""
    p.label = "ventana"; m = (a + b) / 2; W, H = b - a, z1 - z0
    p.stone((m, -.06, z0 - .035), (W + .16, D.THICK + .08, .09), "Piedra", c=.018, rough=.004, tone=1.05)
    for s in (-1, 1): p.box((m + s * (W/2 - .02), 0, (z0 + z1) / 2), (.05, D.THICK - .06, H), "Revoque", 2, c=.004, hew=0)
    p.box((m, 0, z1 - .02), (W, D.THICK - .06, .05), "RobleOscuro", 0, c=.004); y = .10
    for s in (-1, 1): p.box((m + s * (W/2 - .07), y, (z0 + z1) / 2), (.075, .09, H - .02), "RobleOscuro", 2, c=.010)
    for z in (z0 + .045, z1 - .075): p.box((m, y, z), (W - .1, .09, .075), "RobleOscuro", 0, c=.010)
    p.box((m, y, (z0 + z1) / 2), (.065, .085, H - .10), "RobleOscuro", 2, c=.010); zt = z0 + H * .70; p.box((m, y, zt), (W - .12, .085, .06), "RobleOscuro", 0, c=.010)
    for s in (-1, 1):
        x0, x1 = sorted((m + s * .033, m + s * (W/2 - .108)))
        for q0, q1, g in ((z0 + .083, zt - .03, "Vidrio"), (zt + .03, z1 - .113, "VidrioAzul")):
            p.box(((x0 + x1) / 2, y, (q0 + q1) / 2), (x1 - x0, .004, q1 - q0), g, 2, c=.0005, hew=0); pitch = .15; k = 1.45 # lead: lines z = +-k x + c clipped to the pane
            c = -40
            for sg in (-1, 1):
                for c in range(-30, 31):
                    f = lambda x: sg * k * (x - m) + c * pitch * k * .72 + (z0 + z1) / 2; pts = [(x, f(x)) for x in (x0, x1) if q0 <= f(x) <= q1] + [((q - (z0 + z1) / 2 - c * pitch * k * .72) / (sg * k) + m, q) for q in (q0, q1)]
                    pts = [t for t in pts if x0 - 1e-6 <= t[0] <= x1 + 1e-6]
                    if len(pts) >= 2 and math.dist(pts[0], pts[1]) > .03: p.sweep([(pts[0][0], y, pts[0][1]), (pts[1][0], y, pts[1][1])], (.007, .012), "Hierro", up=(0, 1, 0), c=.0015, seg=0, caps=False)


def leaf(p, b, z1, grand):
    """Shut plank door (one leaf, or two for the Boss's) with straps and a ring, 9 cm inside the frame's face."""
    p.label = "hoja"; y = -.17
    for s in ((-1, 1) if grand else (1,)):
        x0, x1 = (0.003 if s > 0 else -b + .008, b - .008 if s > 0 else -.003) if grand else (-b + .008, b - .008); n = 4 if grand else 5; w = (x1 - x0) / n
        for i in range(n): p.box((x0 + w * (i + .5), y, z1 / 2 + .012), (w - .003, .05, z1 - .024), "RobleOscuro" if grand else "Roble", 2, c=.008, hew=.0015, vary=.13)
        for z in (.38, z1 - .42): # strap hinges ending in a leaf
            hx, tip = (x1, x0 + .06) if s > 0 else (x0, x1 - .06); d = 1 if tip > hx else -1; p.push(at(0, y - .030, z)); o = [(hx, -.035), (tip - d * .12, -.022), (tip - d * .07, -.045), (tip, 0), (tip - d * .07, .045), (tip - d * .12, .022), (hx, .035)]; p.prism(o if d > 0 else o[::-1], .010, "Hierro", c=.002); p.pop()
            for q in (.08, .32, .60): p.nail((hx + (tip - hx) * q, y - .034, z), (0, -1, 0), .012)
        hx = x0 + .10 if s > 0 else x1 - .10; p.push(at(hx, y - .032, 1.08)); p.prism([(0, -.075), (.04, 0), (0, .075), (-.04, 0)], .014, "Hierro", c=.003); N = 14; p.sweep([(.045 * sin(2 * pi * i / N), -.018, -.045 - .045 * cos(2 * pi * i / N) + .02) for i in range(N + 1)], (.011, .011), "Laton" if grand else "Hierro", up=(0, 1, 0), n=6, seg=0, caps=False); p.pop()


def big_leaves(p, b, z1):
    """The two entrance leaves, open outwards against the wall."""
    p.label = "hoja"
    for s in (-1, 1):
        p.push(at(s * (b + .02), .33, 0) @ rot("Z", s * 78)); w = b - .01; n = 5 # pivot at the hinge; the leaf runs towards the middle when shut
        for i in range(n): p.box((-s * w * (i + .5) / n, 0, z1 / 2 + .02), (w / n - .004, .07, z1 - .03), "RobleOscuro", 2, c=.010, hew=.002, vary=.13)
        for z in (.45, 1.5, z1 - .45): p.box((-s * w * .5, -.045, z), (w - .06, .03, .15), "Roble", 0, c=.009)
        for z in (.45, z1 - .45): p.box((-s * w * .46, .042, z), (w * .88, .012, .07), "Hierro", 0, c=.003, hew=0)
        p.pop()


def pie_derecho(seed=1):
    """Post at the joint of two modules, floor to wall plate, on a stone foot."""
    p = Piece("PieDerecho", seed); y = -HALF - .045; p.label = "basa"; p.stone((0, y - .02, .17), (.38, .22, .34), "Piedra", c=.028, rough=.007)
    p.label = "poste"; p.sweep([(0, y, .34), (0, y, 3.62), (0, y, 3.95), (0, y, TOP)], [(.25, .20), (.25, .20), (.27, .24), (.30, .30)], "VigaOscura", up=(0, 1, 0), c=.020, hew=.006, seg=.35)
    for x, z in ((-.05, STONE_H + .075), (.05, STONE_H + .055), (-.06, TOP - .12), (.06, TOP - .16)): p.peg((x, y - .10 - (.04 if z > 3 else 0), z), (0, -1, 0), .014)
    return p


def esquina(seed=1):
    """Corner post on the skirting: the rails of both walls die in it. Its corner at the origin, the room to +X -Y."""
    p = Piece("PosteEsquina", seed); p.box((.075, -.075, (STONE_H + TOP) / 2 + .03), (.21, .21, TOP - STONE_H - .06), "VigaOscura", 2, c=.018, hew=.005, seg=.35)
    return p


def pilar(seed=1):
    """Great post: stone base, chamfered shaft, carved collar with the four shields, braces on four sides (three metres up)."""
    p = Piece("Pilar", seed); y = D.POST_Y[0]; top = D.roof(y) - .17 - .28; p.label = "basa"
    p.stone((0, 0, .09), (.66, .66, .18), "Piedra", c=.03, rough=.006); p.stone((0, 0, .31), (.54, .54, .26), "Piedra", c=.045, rough=.006, tone=1.05)
    p.label = "fuste"; p.sweep([(0, 0, .44), (0, 0, .70), (0, 0, .78), (0, 0, 2.35), (0, 0, 2.43), (0, 0, top)], [(.38, .38), (.38, .38), (.34, .34), (.34, .34), (.38, .38), (.36, .36)], "VigaOscura", up=(0, 1, 0), c=.035, hew=.006, seg=.4)
    p.box((0, 0, 2.62), (.47, .47, .10), "RobleOscuro", 0, c=.022); p.box((0, 0, 3.06), (.47, .47, .08), "RobleOscuro", 0, c=.020); p.box((0, 0, .52), (.44, .44, .05), "Hierro", 0, c=.008, hew=0)
    for k in range(4):
        p.push(rot("Z", 90 * k)); q = .25; p.label = "escudo"; p.push(at(0, -.215, 2.84)); p.prism([((a - .5) * q, (.5 - b) * q * 1.2) for a, b in TF.shield()][::-1], .06, "Escudo", c=.006, fit=True); p.pop()
        for z in (.52,): [p.nail((x, -.222, z), (0, -1, 0), .014) for x in (-.13, 0, .13)]
        p.pop()
    p.label = "tornapunta"; N = 9
    tie, plate, aisle = 4.75 - .15, top, 4.0 - .12
    def brace(k, z0, reach, z1, w=.14, d=.17):
        p.push(rot("Z", 90 * k)); p.sweep([(.15 + reach * (1 - cos(i / N * pi / 2)), 0, z0 + (z1 + .035 - d/2 - z0) * sin(i / N * pi / 2)) for i in range(N + 1)], (w, d), "VigaOscura", up=(0, 1, 0), c=.016, hew=.005, seg=.3)
        for z in (z0 + .18,): p.peg((.15, -w/2, z), (0, -1, 0), .013)
        p.pop()
    brace(0, top - 2.0, 1.45, plate, .17, .21); brace(2, top - 2.0, 1.45, plate, .17, .21); brace(3, 3.15, .62, aisle)
    p.label = "capitel"; p.box((0, 0, 4.93), (.50, .50, .12), "RobleOscuro", 0, c=.024); p.box((0, 0, 4.83), (.42, .42, .08), "RobleOscuro", 0, c=.018)   # where the great arch springs
    return p


def cercha(seed=1):
    """One frame of the roof across the hall at x = 0: great arch between the pillars, collar and king post over it, aisle ties and struts, principal rafters. Pivot on the floor at the hall's middle."""
    p = Piece("Cercha", seed); b = D.POST_Y[1] - D.YC; R = lambda y: D.roof(y + D.YC); e = D.IY1 - D.YC; zc, spring, N = R(0) - 2.60, 4.99, 24
    arc = lambda t, k=0: ((b - .28 + k) * cos(t), spring + (zc - .29 - spring + k) * sin(t)); p.label = "arco"
    p.sweep([(0, *arc(math.pi * i / N)) for i in range(N + 1)], (.24, .30), "VigaOscura", up=(1, 0, 0), c=.026, hew=.007, seg=.35)
    p.label = "collar"; q = (R(0) - .25 - zc) / D.PITCH; p.beam((0, -q, zc), (0, q, zc), .24, .30, c=.022, hew=.007, seg=.45)
    p.label = "pendolon"; p.sweep([(0, 0, zc - .30), (0, 0, zc + .30), (0, 0, zc + .42), (0, 0, R(0) - .38)], [(.30, .30), (.30, .30), (.21, .21), (.23, .23)], "VigaOscura", up=(0, 1, 0), c=.022, hew=.004, seg=.4)
    p.lathe([(.03, 0), (.075, .03), (.095, .08), (.07, .13), (.06, .17)], "RobleOscuro", n=14, m=at(0, 0, zc - .45))
    for s in (-1, 1):
        p.label = "par"; p.beam((0, 0, R(0) - .17), (0, s * (e + .12), R(e + .12) - .17), .22, .33, c=.018, hew=.006, seg=.6)
        p.label = "riostra"
        for t, y in ((.42, 3.95), (.86, 3.05)): a = arc(t, .06); p.beam((0, s * a[0], a[1]), (0, s * y, R(y) - .28), .15, .19, c=.014, hew=.005); p.peg((-.12, s * a[0], a[1]), (-1, 0, 0), .014); p.peg((.12, s * a[0], a[1]), (1, 0, 0), .014)
        p.label = "tirante"; p.beam((0, s * (e + .10), 4.0), (0, s * b, 4.0), .20, .24, c=.02, hew=.007, seg=.4); p.peg((-.18, s * b, 4.03), (-1, 0, 0), .016); p.peg((.18, s * b, 3.95), (1, 0, 0), .016)
        p.label = "puntal"; p.beam((0, s * 5.15, 4.08), (0, s * 6.55, R(6.55) - .28), .17, .20, c=.016, hew=.006); p.peg((-.11, s * 5.22, 4.02), (-1, 0, 0), .013); p.peg((.11, s * 5.22, 4.02), (1, 0, 0), .013)
        for x in (-.123, .123): p.box((x, s * 2.2, zc), (.012, .10, .34), "Hierro", 2, c=.002, hew=0)
    return p


def viga(L, w, h, name, seed=1):
    """Straight timber along X, pivot in the middle of its top face."""
    p = Piece(name, seed); p.label = "viga"; p.beam((-L/2, 0, -h/2), (L/2, 0, -h/2), w, h, c=.022, hew=.007, seg=.45); return p


def cabio(seed=1):
    """Common rafter of the south slope with its boards' nailing line; pivot on the ridge line at the roof boards' underside."""
    p = Piece("Cabio", seed); e = D.IY1 - D.YC + .12; dz = D.roof(D.YC + e) - D.RIDGE; p.label = "cabio"; p.beam((0, 0, -.085), (0, -e, dz - .085), .12, .17, c=.012, hew=.005, seg=.6); return p


def tablazon(L=6.0, seed=1, hole=(0, 0)):
    """Roof boards of one bay, south slope: pivot on the ridge line. hole: from and to, metres from the ridge, open between the two middle rafters."""
    p = Piece("Tablazon", seed); p.label = "tabla"; e = D.Y1 - D.YC; dz = D.RIDGE - D.WALL_TOP; S = math.hypot(e, dz); n = 43; u = Vector((0, -e, -dz)) / S; nn = Vector((0, -dz, e)) / S; w = D.HOLE; r = p.rng
    for i in range(n):
        c = u * (S * (i + .5) / n) + nn * .014; cuts = [-L/2, r.uniform(-L * .3, L * .3), L/2]
        for a, b in [(-L/2, -w), (w, L/2)] if hole[0] < -c.y < hole[1] else zip(cuts, cuts[1:]): p.sweep([(a + .001, c.y, c.z), (b - .001, c.y, c.z)], (S / n - .004, .028), "Tablazon", up=nn, c=.005, hew=.002, seg=1.2, vary=.17)
    k = dz / e; back = lambda x0, x1, d0, d1: p.sheet(lambda a, b: (x0 + a * (x1 - x0), -(d0 + b * (d1 - d0)), -k * (d0 + b * (d1 - d0)) + .032), 1, 1, "Carbon", thick=.004) if d1 - d0 > .01 else None
    if hole[1]: back(-L/2, -w, 0, e); back(w, L/2, 0, e); back(-w, w, 0, hole[0]); back(-w, w, hole[1], e)
    else: back(-L/2, L/2, 0, e)
    return p


def leaded(p, x0, x1, z0, z1, y=0.0, step=.13):
    """Clear glass in diamond leads, facing -Y."""
    p.label = "vidrio"; p.push(at(0, y, 0)); p.prism([(x0, z0), (x1, z0), (x1, z1), (x0, z1)], .008, "Vidrio", c=.0005, vary=0, wear=0); p.pop(); p.label = "plomo"; k = 1.35
    for s in (-1, 1):
        c = z0 - k * (x1 - x0) if s > 0 else z0
        while c < z1 + (0 if s > 0 else k * (x1 - x0)):
            f = lambda x: c + s * k * (x - x0); g = lambda z: x0 + (z - c) / (s * k); q = sorted({(round(x, 5), round(z, 5)) for x, z in ((x0, f(x0)), (x1, f(x1)), (g(z0), z0), (g(z1), z1)) if x0 - 1e-6 <= x <= x1 + 1e-6 and z0 - 1e-6 <= z <= z1 + 1e-6})
            if len(q) > 1 and math.dist(q[0], q[-1]) > .03: p.sweep([(q[0][0], y, q[0][1]), (q[-1][0], y, q[-1][1])], (.009, .015), "Hierro", up=(0, 1, 0), c=.0015, seg=0, caps=False)
            c += step * k


def lucarna(seed=1):
    """Dormer on the south slope: open to the hall between two rafters, leaded window, plaster cheeks. Pivot on the floor at the hall's middle; the shingles over it are the game's."""
    p = Piece("Lucarna", seed); (d0, d1), top, w, W = D.DORMER_D, D.DORMER_TOP, D.HOLE, .70; low = D.RIDGE - D.PITCH * d1; r = p.rng; p.label = "mejilla"
    for s in (-1, 1): p.push(at(s * (w + W) / 2, 0, 0) @ rot("Z", 90)); p.prism([(-d1, low + .042), (-d0 - .046, top), (-d1, top)], W - w, "Revoque", c=.001, vary=0, wear=0); p.pop()
    p.label = "cielo"; n = 5
    for i in range(n): x = -w + 2 * w * (i + .5) / n; p.box((x, -(d0 + d1) / 2 - .02, top + .012), (2 * w / n - .004, d1 - d0 + .10, .028), "Tablazon", 1, c=.004, hew=.001)
    p.label = "marco"; y = -d1 - .02
    for s in (-1, 1): p.box((s * (W - .11), y, (low + top) / 2), (.22, .20, top - low + .06), "VigaOscura", 2, c=.016, hew=.004); p.box((s * (w - .025), y + .05, (low + top) / 2 + .05), (.07, .12, top - low - .10), "RobleOscuro", 2, c=.008)
    p.box((0, y - .01, top + .04), (2 * W + .10, .22, .17), "VigaOscura", 0, c=.016, hew=.004); p.box((0, y - .02, low + .05), (2 * W + .06, .26, .14), "VigaOscura", 0, c=.016, hew=.004); p.box((0, y + .05, (low + top) / 2 + .05), (.05, .09, top - low - .10), "RobleOscuro", 2, c=.006)
    leaded(p, -w + .01, w - .01, low + .11, top - .04, y + .05)
    p.label = "frontón"; p.push(at(0, -d1 + .06, 0)); p.prism([(-W, top + .02), (W, top + .02), (0, top + .02 + W * D.DORMER_RISE)], .16, "Revoque", c=.001, vary=0, wear=0); p.pop()
    p.label = "brochal"; z = lambda d: D.RIDGE - D.PITCH * d - .085
    for d in (d0 - .05, d1 + .10): p.beam((-w - .02, -d, z(d)), (w + .02, -d, z(d)), .12, .17, c=.012, hew=.004)
    return p


def linterna(seed=1):
    """Lantern on the ridge: the smoke louvre of a medieval hall, glazed. Open to the hall below; its pyramid of shingles is the game's. Pivot on the floor at the hall's middle."""
    p = Piece("Linterna", seed); w, d, W, R = D.HOLE, D.LANTERN_D, .82, D.RIDGE; sill, head = R + .52, R + 1.46; k = D.PITCH; p.label = "cajon"
    for s in (-1, 1):
        p.push(at(s * (w + W) / 2, 0, 0) @ rot("Z", 90))
        for o in ([(0, R + .042), (0, sill), (-W, sill), (-W, R + .042 - k * W)], [(0, R + .042), (W, R + .042 - k * W), (W, sill), (0, sill)]): p.prism(o, W - w, "Tablazon", c=.001, wear=0)
        p.pop(); p.box((0, s * (d + W) / 2, (R + .042 - k * d + sill) / 2), (2 * w + .02, W - d, sill - R - .042 + k * d), "Tablazon", 0, c=.002)
    p.label = "marco"
    for z, h, q in ((sill, .12, W + .06), (head, .16, W + .04)):
        for s in (-1, 1): p.box((0, s * (q - .10), z), (2 * q, .20, h), "VigaOscura", 0, c=.014, hew=.004); p.box((s * (q - .10), 0, z), (.20, 2 * q - .38, h), "VigaOscura", 1, c=.014, hew=.004)
    for a in (-1, 0, 1):
        for b in (-1, 0, 1):
            if a or b: p.box((a * (W - .10), b * (W - .10), (sill + head) / 2), ((.17, .17) if a and b else (.10, .10)) + (head - sill - .10,), "VigaOscura", 2, c=.012, hew=.004)
    for i in range(4): p.push(rot("Z", 90 * i)); [leaded(p, x0, x1, sill + .05, head - .07, -(W - .10)) for x0, x1 in ((-W + .18, -.045), (.045, W - .18))]; p.pop()
    p.label = "cielo"; n = 9
    for i in range(n): x = -W + 2 * W * (i + .5) / n; p.box((x, 0, head + .09), (2 * W / n - .004, 2 * W, .03), "Tablazon", 1, c=.004, hew=.001)
    p.label = "brochal"
    for s in (-1, 1): y = d + .05; p.beam((-w - .02, s * y, R - k * y - .085), (w + .02, s * y, R - k * y - .085), .12, .17, c=.012, hew=.004)
    return p


def hastial(seed=1):
    """Gable over an end wall: pivot at the wall's middle at the floor, inside to -Y; round window with the guild's colours."""
    p = Piece("Hastial", seed); e = D.Y1 - D.YC; z0, z1 = TOP, D.RIDGE; R = lambda x: z1 - (z1 - z0) * abs(x) / e; cz, r = 8.05, .98; N = 32; p.label = "revoque"
    # plaster as strips so the round hole stays open
    xs = [-e, -6.5, -4.5, -2.6, -1.4] + [-r + 2 * r * i / 20 for i in range(21)] + [1.4, 2.6, 4.5, 6.5, e]
    def slab(x0, x1, lo, hi):
        o = [(x0, lo(x0)), (x1, lo(x1)), (x1, hi(x1)), (x0, hi(x0))]; o = [q for i, q in enumerate(o) if i == 0 or math.dist(q, o[i-1]) > .01]
        if len(o) < 3 or math.dist(o[0], o[-1]) < .01: o = o[:-1]
        if len(o) >= 3: p.push(at(0, .0, 0)); p.prism(o, .41, "Revoque", c=.0003, vary=0, wear=0); p.pop()
    circ = lambda x: math.sqrt(max(0, r * r - x * x))
    for x0, x1 in zip(xs, xs[1:]):
        m = (x0 + x1) / 2
        if abs(m) < r: slab(x0, x1, lambda x: z0, lambda x: cz - circ(x)); slab(x0, x1, lambda x: cz + circ(x), R)
        else: slab(x0, x1, lambda x: z0, R)
    p.label = "entramado"; y = -HALF - .015 + .07
    p.beam((-e + .2, y, z0 + .10), (e - .2, y, z0 + .10), .14, .20, c=.018, hew=.006)
    low, high = 6.45, 9.42; reach = lambda z: (z1 - z) / (z1 - z0) * e - .34
    for z in (low, high): p.beam((-reach(z), y, z), (reach(z), y, z), .14, .19, c=.016, hew=.005)
    post = lambda x, a, b: p.beam((x, y, a), (x, y, b), .14, .20, c=.016, hew=.005, up=(1, 0, 0)); post(0, high + .09, R(0) - .30); post(0, z0 + .18, low - .09)
    for s in (-1, 1):
        p.beam((0, y, z1 - .20), (s * (e - .1), y, R(e - .1) - .20 + .02), .14, .22, c=.016, hew=.005)
        for x, a in ((1.32, z0 + .18), (2.9, z0 + .18), (4.5, z0 + .18), (6.1, z0 + .18)): b = min(R(x) - .30, low - .09); post(s * x, a, b)
        for x in (1.32, 2.9): post(s * x, low + .09, min(R(x) - .30, high - .09))
        curved(p, (s * 2.82, low + .14), (s * 1.42, high - .16), s * .12, .13); curved(p, (s * 4.42, z0 + .24), (s * 2.98, low - .14), s * .12, .13); curved(p, (s * 6.02, z0 + .24), (s * 4.58, low - .14), s * .12, .13)
    p.label = "roseton"; p.hoop((0, 0, 0), r - .10, .30, .16, "Piedra", 40, m=at(0, -.13, cz) @ rot("X", 90)); q = r - .10
    for i in range(8):
        a = i * pi / 4; p.sweep([(.26 * cos(a), .0, cz + .26 * sin(a)), ((q + .01) * cos(a), .0, cz + (q + .01) * sin(a))], (.045, .06), "RobleOscuro", up=(0, 1, 0), c=.006, seg=0)
        b = a + pi / 8; g = ("VidrioAzul", "Vidrio")[i % 2]; o = [(.26 * cos(a), cz + .26 * sin(a))] + [(q * cos(a + pi / 4 * k / 5), cz + q * sin(a + pi / 4 * k / 5)) for k in range(6)] + [(.26 * cos(a + pi/4), cz + .26 * sin(a + pi/4))]; p.prism(o, .006, g, c=.0005, wear=0)
    p.hoop((0, 0, 0), .24, .06, .045, "RobleOscuro", 24, m=at(0, 0, cz) @ rot("X", 90)); p.prism([(.245 * cos(2 * pi * i / 20), cz + .245 * sin(2 * pi * i / 20)) for i in range(20)], .006, "VidrioRojo", c=.0005, wear=0)
    return p


APRON = (-8.75, -6.75, 7.45, 10.55)      # stone floor in front of the hearth (x0, x1, y0, y1)
SILLSTONE = (-2.0, 1.0, -3.75, -2.35)    # flags inside the entrance


def piso(seed=1):
    """Boards along Y with broken joints, stone aprons let in flush. Top at z = 0."""
    p = Piece("Piso", seed); r = p.rng; p.label = "tabla"
    def rows(x0, x1, w):
        n = round((x1 - x0) / w); return [(x0 + (x1 - x0) * i / n, x0 + (x1 - x0) * (i + 1) / n) for i in range(n)]
    for a, b, hole in ((D.IX0, APRON[1], APRON if D.MODO == "lleno" else None), (APRON[1], SILLSTONE[0], None), (SILLSTONE[0], SILLSTONE[1], SILLSTONE), (SILLSTONE[1], D.IX1, None)):
        for x0, x1 in rows(a, b, .245):
            spans = [(D.IY0, D.IY1)] if not hole else [s for s in ((D.IY0, hole[2]), (hole[3], D.IY1)) if s[1] - s[0] > .05]
            for y0, y1 in spans:
                y = y0
                while y < y1 - 1e-3:
                    e = min(y1, y + r.uniform(1.9, 3.6)); e = y1 if y1 - e < .8 else e
                    p.box(((x0 + x1) / 2, (y + e) / 2, -.016 - r.uniform(0, .0012)), (x1 - x0 - .004, e - y - .003, .032), "Piso", 1, c=.004, hew=.0012, seg=1.1, vary=.15, wear=-.25)
                    for q in (y + .06, e - .06): [p.nail((x0 + (x1 - x0) * t, q, -.0025), (0, 0, 1), .006) for t in (.22, .78)]
                    y = e
    p.label = "losa"
    for x0, x1, y0, y1 in ((APRON, SILLSTONE) if D.MODO == "lleno" else (SILLSTONE,)):   # the hearth's apron comes with the hearth
        nx, ny = max(2, round((x1 - x0) / .66)), max(2, round((y1 - y0) / .62)); sx, sy = (x1 - x0) / nx, (y1 - y0) / ny
        for i in range(nx):
            for j in range(ny): p.stone((x0 + sx * (i + .5), y0 + sy * (j + .5), -.030), (sx - .010, sy - .010, .06), "Piedra", c=.010, rough=.0015, tone=r.uniform(.85, 1.05))
    p.sheet(lambda u, v: (D.IX0 - .2 + u * 17.9, D.IY0 - .2 + v * 17.9, -.040), 1, 1, "Carbon", thick=.004); return p


def chimenea(seed=1):
    """Great hearth, 3 m wide: pivot on the wall's inner face at the floor, front to -Y (into the room)."""
    p = Piece("Chimenea", seed); r = p.rng; D0 = .95; W = 2.9; ow, oh = 1.60, 1.30; f = -D0; p.label = "jamba"
    def pier(x0, x1, z0, z1, y0, y1): # stones on front and both cheeks
        n = round((z1 - z0) / .27); h = (z1 - z0) / n
        for i in range(n):
            k = 1 + (i % 2); 
            for j in range(k): w = (x1 - x0) / k; p.stone((x0 + w * (j + .5), (y0 + y1) / 2, z0 + h * (i + .5)), (w - .010, y1 - y0, h - .010), "Piedra", c=.024, rough=.012, bulge=.008, tone=r.uniform(.84, 1.1))
    for s in (-1, 1):
        a, b = sorted((s * ow/2, s * W/2)); pier(a, b, .0, oh + .02, f, -.01)
        a, b = sorted((s * (ow/2 - .10), s * (W/2 - .12))); p.box((s * (ow/2 + W/2) / 2, -D0/2, oh/2), (.60, D0 - .06, oh), "Argamasa", 2, c=.002, hew=0)
    # arch of voussoirs over the opening
    p.label = "arco"; n = 11; rise = .26; span = ow / 2 + .06; Rr = (span * span + rise * rise) / (2 * rise); cz = oh + .02 + rise - Rr - .18; th = math.asin(span / Rr)
    for i in range(n):
        a0, a1 = pi/2 + th - 2 * th * i / n, pi/2 + th - 2 * th * (i + 1) / n; g = .004; key = i == n // 2; ro = Rr + (.38 if key else .31)
        o = [(Rr * cos(a1) - g, cz + Rr * sin(a1)), (ro * cos(a1) - g, cz + ro * sin(a1)), (ro * cos(a0) + g, cz + ro * sin(a0)), (Rr * cos(a0) + g, cz + Rr * sin(a0))]; p.push(at(0, f + (.29 if key else .30), 0)); p.prism(o, .66 if key else .60, "Piedra", c=.018, tone=r.uniform(.88, 1.1), hew=.006); p.pop()
    p.label = "frente"; zt = 1.92
    # stones over the arch up to the mantel shelf
    for row, (za, zb) in enumerate(((oh + .02, 1.62), (1.62, zt))):
        x = -W/2
        while x < W/2 - 1e-3:
            w = r.uniform(.32, .55); w = W/2 - x if W/2 - x - w < .22 else w; p.stone((x + w/2, (f + .035) / 2, (za + zb) / 2), (w - .010, -f - .035, zb - za - .010), "Piedra", c=.024, rough=.012, bulge=.008, tone=r.uniform(.84, 1.08)); x += w
    p.label = "repisa"; p.box((0, -.52, zt + .085), (W + .30, 1.10, .17), "VigaOscura", 0, c=.026, hew=.010, seg=.25)
    for s in (-1, 1): p.push(at(s * (W/2 - .20), 0, 0) @ rot("Z", 90)); p.prism([(f + .05, zt), (f + .05, zt - .42), (f - .02, zt - .40), (f - .07, zt - .22), (f - .115, zt - .05), (f - .115, zt)], .20, "Piedra", c=.016); p.pop()
    # breast narrowing to the roof
    p.label = "campana"; z = zt + .17; zend = 5.05; rows = 11; h = (zend - z) / rows
    for i in range(rows):
        t = (i + .5) / rows; hw = (W/2 - .10) * (1 - t) + .62 * t; d = .84 * (1 - t) + .50 * t; k = 5 if i % 2 else 4
        if t > .55: k -= 1
        cuts = [-hw + 2 * hw * (j + (r.uniform(-.13, .13) if 0 < j < k else 0)) / k for j in range(k + 1)]
        for a, b in zip(cuts, cuts[1:]): p.stone(((a + b) / 2, -d/2, z + h * (i + .5)), (b - a - .009, d, h - .009), "Piedra", c=.022, rough=.011, bulge=.007, tone=r.uniform(.84, 1.08))
        p.box((0, -d/2 + .02, z + h * (i + .5)), (2 * hw - .05, d - .03, h + .002), "Argamasa", 0, c=.002, hew=0)
    # firebox
    p.label = "fogon"; p.box((0, -.125, .72), (ow + .1, .06, 1.44), "Carbon", 0, c=.002, hew=0); p.box((0, -.45, 1.60), (ow + .1, .86, .05), "Carbon", 0, c=.002, hew=0)
    for s in (-1, 1): p.box((s * (ow/2 - .010), -.42, .66), (.03, .80, 1.32), "Carbon", 2, c=.002, hew=0)
    for i in range(4): p.stone((-.6 + .4 * i, -D0/2 + .02, .035), (.39, D0 - .10, .07), "PiedraOscura", c=.012, rough=.004)
    p.label = "lenos"; z = .07
    for s in (-1, 1): # firedogs
        x = s * .42; p.beam((x, -.72, z + .10), (x, -.16, z + .10), .035, .035, "Hierro", c=.005, hew=0); p.beam((x, -.72, z), (x, -.72, z + .34), .034, .034, "Hierro", up=(0, 1, 0), c=.005, hew=0); p.beam((x, -.17, z), (x, -.17, z + .10), .034, .034, "Hierro", up=(0, 1, 0), c=.005, hew=0); p.lathe([(.02, 0), (.036, .02), (.036, .04), (.012, .065), (.002, .07)], "Laton", n=12, m=at(x, -.72, z + .335)); p.beam((x - .07, -.72, z + .012), (x + .07, -.72, z + .012), .03, .024, "Hierro", c=.004, hew=0)
    for a, b, q in (((-.58, -.30, .245), (.56, -.36, .245), .068), ((-.52, -.52, .240), (.55, -.47, .240), .062), ((-.40, -.42, .355), (.50, -.38, .352), .058)): p.sweep([a, b], (2 * q, 2 * q), "Carbon", up=(0, 0, 1), n=11, hew=.012, seg=.16, tone=1.6, c=.008); p.sweep([Vector(a).lerp(Vector(b), .30) + Vector((0, -.0, .012)), Vector(a).lerp(Vector(b), .70) + Vector((0, 0, .012))], (2 * q + .004,) * 2, "Brasa", n=11, hew=.022, seg=.08, c=.02)
    for i in range(46): x, y = r.gauss(0, .24), -.42 + r.gauss(0, .11); s_ = r.uniform(.02, .045); p.stone((max(-.6, min(.6, x)), max(-.66, min(-.2, y)), z + s_ * .45), (s_ * 1.5, s_ * 1.3, s_), "Brasa" if r.random() < .5 else "Carbon", c=.004, rough=.006)
    p.label = "llama"
    for x, y, h, q in ((-.24, -.42, .46, .085), (-.05, -.38, .64, .11), (.16, -.42, .52, .095), (.32, -.36, .34, .07), (-.38, -.36, .28, .06), (.05, -.50, .36, .07)): p.flame((x, y, .30), h, q)
    p.lights.append(((0, -.62, .62), 120, .28))
    # on the mantel and over it: shield, crossed swords, candles, trophies
    from muebles import espada, jarra, libro
    zs = 3.16; slope = math.degrees(math.atan(.34 / (zend - zt - .17))); face = .84 - .34 * (zs - zt - .17) / (zend - zt - .17)
    p.push(at(0, -face, zs) @ rot("X", -slope))  # the breast leans back: everything hangs parallel to it
    for s in (-1, 1): espada(p, at(s * .66, -.040 - .032 * (s > 0), .58) @ rot("Y", s * 47), 1.62, .070, ("CueroRojo", "CueroAzul")[s > 0])
    p.label = "escudo"; q = .74; p.push(at(0, -.135, -.02)); p.prism([((a - .5) * q, (.5 - b) * q * 1.2) for a, b in TF.shield()][::-1], .06, "Escudo", c=.014, fit=True)
    rim = [((a - .5) * (q + .03), -.018, (.5 - b) * (q + .03) * 1.2) for a, b in TF.shield()]; p.sweep(rim + rim[:1], (.055, .035), "Laton", up=(0, 1, 0), c=.006, seg=0, caps=False); p.pop()
    p.box((0, -.055, .12), (.30, .11, .10), "Hierro", 0, c=.006, hew=0); p.pop()
    zt += .17
    for x, h in ((-1.42, .20), (-1.30, .14), (1.40, .17)): p.label = "vela"; p.lathe([(.045, 0), (.05, .006), (.02, .012), (.02, .02)], "Laton", n=14, m=at(x, -.82, zt)); p.candle((x, -.82, zt + .018), h, .021); 
    p.lights += [((-1.36, -.86, zt + .30), 9, .04), ((1.40, -.86, zt + .28), 7, .04)]
    libro(p, 1.08, -.86, zt, .18, .25, .05, 14, "CueroVerde"); libro(p, 1.08, -.86, zt + .05, .17, .23, .04, -8, "CueroRojo"); jarra(p, -1.02, -.88, zt, 30, False)
    p.label = "atizadores"; x = W/2 + .16 # poker and shovel on a stand
    p.lathe([(.10, 0), (.10, .012), (.03, .03), (.013, .05), (.012, .74), (.02, .76), (.002, .79)], "Hierro", n=14, m=at(x, -.66, 0)); p.beam((x - .09, -.66, .68), (x + .09, -.66, .68), .012, .012, "Hierro", c=.002, hew=0)
    for s in (-1, 1): p.sweep([(x + s * .08, -.667, .10), (x + s * .08, -.667, .80)], (.012, .012), "Hierro", up=(0, 1, 0), n=6, seg=0); p.lathe([(.008, 0), (.016, .012), (.003, .03)], "Laton", n=8, m=at(x + s * .08, -.667, .795))
    p.box((x + .08, -.667, .125), (.09, .012, .13), "Hierro", 2, c=.003, hew=0); return p


def lena(seed=1):
    """Stacked firewood, 1 m wide, against a wall at +Y."""
    p = Piece("PilaLena", seed); r = p.rng; q = .075
    for row in range(4):
        for i in range(6 - row): p.label = "leno"; x = (i - (5 - row) / 2) * q * 1.98; z = q + row * q * 1.70; R = q * .995; y = r.uniform(-.02, .02); p.sweep([(x, -.22 + y, z), (x, .20 + y, z)], (2 * R, 2 * R), "VigaOscura", up=(0, 0, 1), n=10, hew=.004, seg=.2, c=.004, vary=.2, wear=.9, tone=1.15)
    return p
