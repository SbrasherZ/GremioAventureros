"""Furniture of the sample hall. Pivot: middle of the base (wall pieces: on the wall, at the floor). Front to -Y."""
import math, os
from mathutils import Vector
import piezas
from piezas import Piece, at, rot
import texturas_forma as TF

SEAT, TABLE = 0.45, 0.75
cos, sin, pi = math.cos, math.sin, math.pi


SEAM, VARY = (.007, .24) if piezas.ESTILO == "B" else (.004, .13)  # the painted grain hides the joints between boards


def mesa(L=1.8, W=0.9, seed=1, name="Mesa"):
    p = Piece(name, seed); r = p.rng; top = 0.055; z = TABLE - top / 2
    n = 4; end = 0.13; pw = (W - .012) / n
    p.label = "tabla"
    for i in range(n):
        p.box((0, -W/2 + .006 + pw * (i + .5), z), (L - 2 * end - .004, pw - SEAM, top), "Roble", 0, c=.007 if piezas.ESTILO != "B" else .0035, hew=.0025, seg=.22, vary=VARY)
    for s in (-1, 1):
        p.box((s * (L/2 - end/2), 0, z - .001), (end, W, top + .002), "RobleOscuro", 1, c=.012 if piezas.ESTILO != "B" else .005, hew=.002, seg=.2)
        for y in (-W * .36, -W * .12, W * .12, W * .36): p.peg((s * (L/2 - end/2), y, TABLE), (0, 0, 1), .011, .003)
    x = L/2 - .30; p.label = "pata"
    for s in (-1, 1):
        X = s * x
        # shoe with rounded toes
        o = [(-W*.42, 0), (-W*.24, 0), (-W*.20, .022), (W*.20, .022), (W*.24, 0), (W*.42, 0), (W*.43, .05), (W*.33, .085), (W*.14, .115), (-W*.14, .115), (-W*.33, .085), (-W*.43, .05)]
        p.push(at(X, 0, 0) @ rot("Z", 90)); p.prism(o, .10, "RobleOscuro", c=.009, hew=.003)
        # shaped slab leg with waist, and the bearer under the top
        g = [(-.17, .112), (.17, .112), (.15, .17), (.095, .27), (.085, .38), (.12, .50), (.17, .585), (.17, .60), (-.17, .60), (-.17, .585), (-.12, .50), (-.085, .38), (-.095, .27), (-.15, .17)]
        p.prism(g, .062, "Roble", c=.008, grain=1, hew=.003)
        b = [(-W*.40, .645), (-W*.33, .598), (W*.33, .598), (W*.40, .645), (W*.40, .6965), (-W*.40, .6965)]
        p.prism(b, .085, "RobleOscuro", c=.008, hew=.002); p.pop()
        for y in (-.11, .11): p.peg((X + s * .031, y, .56), (s, 0, 0)); p.peg((X + s * .031, y, .15), (s, 0, 0))
        # tenon of the stretcher and its wedge
        p.label = "travesano"; p.box((X + s * .075, 0, .335), (.092, .044, .085), "RobleClaro", 0, c=.006)
        p.push(at(X + s * .066, 0, .335) @ rot("Y", s * 5)); p.box((0, 0, .01), (.028, .02, .175), "RobleOscuro", 2, c=.004); p.pop(); p.label = "pata"
    p.label = "travesano"; p.beam((-x + .03, 0, .335), (x - .03, 0, .335), .05, .115, "RobleOscuro", c=.01, hew=.003)
    return p


def silla(seed=1, name="Silla", pad="CueroRojo"):
    p = Piece(name, seed); w, d = .45, .43; z = SEAT
    p.label = "pata"
    for s in (-1, 1):
        p.sweep([(s * .185, -.175, 0), (s * .182, -.17, .22), (s * .18, -.165, .415)], [(.038, .038), (.044, .044), (.05, .05)], "RobleOscuro", up=(0, 1, 0), c=.007, hew=.0015, seg=.15)
        back = [(s * .185, .225, 0), (s * .18, .19, .25), (s * .18, .185, .47), (s * .183, .215, .72), (s * .188, .262, .97)]
        p.sweep(back, [(.040, .046), (.042, .050), (.044, .054), (.040, .046), (.036, .040)], "RobleOscuro", up=(0, 1, 0), c=.007, hew=.0015, seg=.12)
        p.lathe([(.015, 0), (.024, .010), (.026, .022), (.018, .034), (.006, .041)], "RobleOscuro", n=12, m=at(s * .1885, .2645, .966))
        p.beam((s * .1835, -.17, .155), (s * .1825, .20, .155), .026, .036, "Roble", c=.006, hew=.001)
        p.beam((s * .180, -.155, .385), (s * .180, .17, .385), .028, .062, "Roble", c=.005, hew=.001)
    p.beam((-.18, .012, .155), (.18, .012, .155), .036, .026, "Roble", c=.006, hew=.001)
    for y in (-.166, .186): p.beam((-.165, y, .385), (.165, y, .385), .028, .062, "Roble", c=.005, hew=.001)
    p.label = "asiento"
    # one dished board, notched round the back posts
    o = [(-.232, -.225), (.232, -.225), (.225, .155), (.155, .155), (.155, .20), (-.155, .20), (-.155, .155), (-.225, .155)]
    p.push(at(0, 0, z - .0165) @ rot("X", -90)); p.prism([(x, -y) for x, y in o][::-1], .033, "Roble", c=.007, hew=.0015); p.pop()
    if pad:
        N = 12
        def f(u, v):
            a, b = 2 * u - 1, 2 * v - 1; q = max(0, (1 - a**6) * (1 - b**6)); return (a * .178, -.035 + b * .155, z - .006 + .030 * q ** .45)
        p.label = "cojin"; p.sheet(f, N, N, pad, thick=.008)
        for i in range(-3, 4):
            for y in (-.187, .117): p.nail((i * .055, y, z + .002), (0, 0, 1), .0075, "Laton")
        for i in range(-2, 3):
            for s in (-1, 1): p.nail((s * .177, -.035 + i * .055, z + .002), (0, 0, 1), .0075, "Laton")
    p.label = "respaldo"
    def rail(z0, h, y0, bow, crest=0, t=.022):
        N = 10; pts = [(-1 + 2 * i / N) for i in range(N + 1)]
        o = [(u * .172, z0) for u in pts] + [(u * .172, z0 + h + crest * (1 - abs(u) ** 1.6)) for u in pts[::-1]]; b0 = len(p.v)
        p.push(at(0, y0, 0)); p.prism(o, t, "Roble", c=.006, hew=.0012); p.pop()
        for i in range(b0, len(p.v)): v = p.v[i]; v.y += bow * (1 - (v.x / .172) ** 2) + (v.z - z0 - h / 2) * .19
    rail(.81, .095, .238, .022, .045); rail(.60, .055, .200, .020)
    for x in (-.09, 0, .09):
        b0 = len(p.v); y = lambda q, x=x: .200 + (q - .6275) * .163 + .02 * (1 - (x / .172) ** 2)
        p.sweep([(x, y(.648), .648), (x, y(.73) + .002, .73), (x, y(.815), .815)], [(.040, .014), (.026, .014), (.040, .014)], "Roble", up=(0, 1, 0), c=.004, seg=.05)
    return p


def banco(L=2.2, seed=1):
    p = Piece("Banco", seed); W = .32
    p.label = "asiento"
    for i, y in enumerate((-.081, .081)): p.box((0, y, SEAT - .024), (L, .157, .048), "Roble", 0, c=.010, hew=.003, seg=.2, vary=.13)
    for s in (-1, 1):
        x = s * (L / 2 - .30); p.label = "pata"; p.push(at(x, 0, 0) @ rot("Z", 90) )
        g = [(-.150, 0), (-.085, 0), (-.060, .055), (0, .085), (.060, .055), (.085, 0), (.150, 0), (.128, .20), (.128, .403), (-.128, .403), (-.128, .20)]
        p.prism(g, .046, "RobleOscuro", c=.007, grain=1, hew=.0025); p.pop()
        for y in (-.075, .075): p.peg((x, y, SEAT), (0, 0, 1), .012, .003)
        p.label = "travesano"; p.box((x + s * .055, 0, .27), (.07, .034, .07), "RobleClaro", 0, c=.005)
        p.push(at(x + s * .050, 0, .27)); p.box((0, 0, 0), (.02, .016, .13), "RobleOscuro", 2, c=.003); p.pop()
    p.label = "travesano"; p.beam((-L/2 + .32, 0, .27), (L/2 - .32, 0, .27), .034, .095, "Roble", c=.008, hew=.003)
    for y in (-.115, .115): p.beam((-L/2 + .32, y, .378), (L/2 - .32, y, .378), .022, .05, "RobleOscuro", c=.005, hew=.002)
    return p


# --- things that lie on furniture -------------------------------------------------------------------------------------
def jarra(p, x, y, z, turn=0, fill=True):
    p.label = "jarra"; p.push(at(x, y, z) @ rot("Z", turn)); r = .043
    p.lathe([(r * 1.06, 0), (r * 1.08, .008), (r, .06), (r * .94, .128), (r * .84, .128), (r * .84, .112), (.004, .112)], "Roble", n=14, tone=1.05)
    for h in (.022, .098): p.hoop((0, 0, h), r * 1.0, .013, .0035, "Laton", 14)
    p.sweep([(0, -r * .9, .106), (0, -r - .030, .102), (0, -r - .038, .066), (0, -r - .026, .036), (0, -r * .95, .032)], (.014, .011), "RobleOscuro", up=(1, 0, 0), c=.003, seg=.02)
    if fill: p.lathe([(r * .83, .108), (r * .83, .124), (r * .6, .132), (.003, .134)], "Lino", n=14, tone=1.2, wob=.12)
    p.pop()


def plato(p, x, y, z, food=True):
    p.label = "plato"; p.push(at(x, y, z)); p.lathe([(.05, 0), (.10, .008), (.115, .02), (.11, .022), (.09, .013), (.003, .011)], "RobleClaro", n=20)
    if food:
        p.lathe([(.03, .010), (.062, .018), (.068, .036), (.052, .058), (.02, .069), (.003, .070)], "Roble", n=14, tone=(1.25, .9, .62), wob=.18, m=at(-.012, .01, 0))
        for i in range(3): p.sweep([(-.05, .035 - i * .025, .0655 - abs(i - 1) * .008), (.03, .035 - i * .025, .0655 - abs(i - 1) * .008)], (.008, .004), "Lino", c=.001, seg=0, tone=1.1)
    p.pop()


def libro(p, x, y, z, w=.17, h=.24, t=.045, turn=0, mat="CueroRojo", up=False):
    """Closed book lying down, or standing with its spine to -Y. z is what it rests on."""
    p.label = "libro"; p.push(at(x, y, z) @ rot("Z", turn)); c = .0045
    if up:
        for s in (-1, 1): p.box((s * (t/2 - c/2), 0, h/2), (c, w, h), mat, 2, c=.0015, hew=0)
        p.box((0, .004, h/2), (t - 2*c + .001, w - .016, h - .014), "Papel", 2, c=.001, hew=0, tone=.95)
        p.box((0, -w/2 + .001, h/2), (t + .001, .010, h), mat, 2, c=.004, hew=0)
        for q in (.16, .30, .84): p.box((0, -w/2 - .0025, h * q), (t + .002, .008, .007), "Laton" if t > .038 else mat, 0, c=.0015, hew=0)
    else:
        for q in (c/2, t - c/2): p.box((0, 0, q), (w, h, c), mat, 1, c=.0015, hew=0)
        p.box((.004, 0, t/2), (w - .014, h - .012, t - 2*c + .001), "Papel", 1, c=.001, hew=0, tone=.95)
        p.box((-w/2 + .003, 0, t/2), (.010, h, t), mat, 1, c=.004, hew=0)
    p.pop()


def abierto(p, x, y, z, turn=0, w=.42, h=.29):
    """Open ledger with curved pages and a ribbon."""
    p.label = "libro"; p.push(at(x, y, z) @ rot("Z", turn)); p.box((0, 0, .005), (w + .02, h + .02, .010), "CueroRojo", 0, c=.003, hew=0)
    for s, cell in ((-1, (1, 0)), (1, (2, 0))):
        def f(u, v, s=s): a = u if s > 0 else 1 - u; return (s * a * w / 2, (v - .5) * h, .012 + .026 * math.sin(min(1, a * 1.9 + .10) * pi * .55) * (1 - a * .55))
        p.sheet(f, 12, 2, "Notas", thick=.002, uv=(cell[0] * .25 + .01, .01, cell[0] * .25 + .24, .24))
        p.box((s * w * .30, 0, .0165), (w * .38, h - .01, .013), "Papel", 1, c=.002, hew=0)
    p.sheet(lambda u, v: (-.006 + u * .012, -h * .5 - .055 + v * .3, .0195 if v > .2 else .003 + v * .0825), 1, 8, "CueroAzul", thick=.0015); p.pop()


def pluma(p, x, y, z, turn=0):
    p.label = "tintero"; p.push(at(x, y, z) @ rot("Z", turn)); p.lathe([(.034, 0), (.036, .006), (.032, .03), (.020, .043), (.022, .05), (.015, .05), (.013, .03), (.003, .028)], "Laton", n=14)
    p.sweep([(0, 0, .024), (.028, 0, .12), (.075, 0, .235)], [(.004, .004), (.004, .004), (.002, .002)], "Papel", n=6, seg=0)
    def f(u, v): t = .3 + .7 * u; b = (v - .5) * .042 * math.sin(min(1, u * 1.15) * pi) ** .6; return (.028 + (t - .43) * .083 + b * .25 + .002 * t * t, b, .032 + t * .205)
    p.sheet(f, 10, 4, "Lino", thick=.001, tone=1.25); p.pop()


def rollo(p, a, b, r=.018, seal=True):
    a, b = Vector(a), Vector(b); d = (b - a).normalized(); p.label = "rollo"
    p.sweep([a, b], (2 * r, 2 * r), "Papel", up=d.orthogonal(), n=12, seg=0, c=.002)
    if seal: m = (a + b) / 2; p.sweep([m - d * .006, m + d * .006], (2 * r + .004,) * 2, "CueroRojo", up=d.orthogonal(), n=12, seg=0, c=.001)


def bolsa(p, x, y, z, s=1.0):
    p.label = "bolsa"; p.push(at(x, y, z)); q = lambda *a: [(r * s, h * s) for r, h in a]
    p.lathe(q((.03, 0), (.055, .006), (.066, .035), (.055, .068), (.027, .088), (.024, .095), (.04, .118), (.036, .119), (.012, .098)), "Cuero", n=16, wob=.22)
    p.hoop((0, 0, .092 * s), .0255 * s, .008 * s, .004 * s, "Cuerda", 12)
    for i in range(6):
        a = i * 1.1 + x * 9; rr = (.085 + .012 * (i % 3)) * s; p.lathe([(.0125, 0), (.013, .0012), (.012, .0032), (.002, .0034)], "Laton", n=10, m=at(rr * cos(a), rr * sin(a), 0))
    p.pop()


def farol(p, x, y, z, h=.34, lit=True, hang=False, w=26):
    """Iron lantern: four posts, panes, roof and ring. z is its base (hang: the ring's top)."""
    k = h / .34; H = .356 * k
    p.label = "farol"; p.push(at(x, y, z - (H if hang else 0))); r = .066 * k
    p.lathe([(r * 1.32, 0), (r * 1.38, .008 * k), (r * 1.2, .020 * k), (r * 1.12, .026 * k), (.004, .026 * k)], "Hierro", n=4, m=rot("Z", 45))
    for i in range(4):
        a = pi / 4 + i * pi / 2; X, Y = 1.13 * r * cos(a), 1.13 * r * sin(a); p.beam((X, Y, .018 * k), (X * .97, Y * .97, .212 * k), .010 * k, .010 * k, "Hierro", up=(1, 0, 0), c=.002, hew=0)
        a = i * pi / 2; q = r * .80; ux, uy = -sin(a), cos(a); X, Y = q * cos(a), q * sin(a)
        p.box((X, Y, .117 * k), (.0025 if i % 2 == 0 else 1.5 * r, 1.5 * r if i % 2 == 0 else .0025, .186 * k), "Vidrio", 2, c=.0005, hew=0)
        p.beam((X * 1.02 - ux * .75 * r, Y * 1.02 - uy * .75 * r, .117 * k), (X * 1.02 + ux * .75 * r, Y * 1.02 + uy * .75 * r, .117 * k), .006 * k, .006 * k, "Hierro", c=.001, hew=0)
    p.lathe([(r * 1.36, .208 * k), (r * 1.42, .216 * k), (r * .80, .262 * k), (r * .5, .275 * k), (r * .52, .290 * k), (r * .2, .305 * k), (.003, .308 * k)], "Hierro", n=4, m=rot("Z", 45))
    N = 12; p.sweep([(.026 * k * cos(2 * pi * i / N), 0, (.330 + .024 * sin(2 * pi * i / N)) * k) for i in range(N + 1)], (.006 * k,) * 2, "Hierro", up=(0, 1, 0), n=6, seg=0, caps=False)
    p.candle((0, 0, .026 * k), .085 * k, .019 * k, lit)
    if lit: p.lights.append((tuple(p.stack[-1] @ Vector((0, 0, .15 * k))), w, .05))
    p.pop()


def silla_jefe(seed=1, name="SillonJefe", grand=True, pad="CueroAzul"):
    p = Piece(name, seed); z = SEAT; W = .66 if grand else .62; D = .60; H = 1.38 if grand else 1.02; x = W / 2 - .035
    p.label = "pata"; yb = lambda q: .255 + max(0, q - .45) * .115
    for s in (-1, 1):
        p.sweep([(s * x, yb(0) + .02, 0), (s * x, yb(0), .3), (s * x, yb(.45), .45), (s * x, yb(H), H)], [(.058, .062), (.062, .066), (.062, .066), (.052, .052)], "RobleOscuro", up=(0, 1, 0), c=.010, hew=.0015, seg=.16)
        p.lathe([(.040, 0), (.048, .012), (.030, .030), (.042, .052), (.046, .072), (.030, .098), (.010, .112), (.002, .115)], "Laton" if grand else "RobleOscuro", n=16, m=at(s * x, yb(H), H - .004))
        p.lathe([(.022, 0), (.034, .012), (.036, .035), (.024, .055), (.030, .075), (.032, .25), (.027, .27), (.034, .29), (.034, .43), (.026, .445), (.034, .46), (.024, .52), (.026, .60), (.034, .612), (.034, .635)], "RobleOscuro", n=16, m=at(s * x, -.265, 0))
        arm = [(s * x, yb(.66) - .01, .672), (s * x, .05, .662), (s * x, -.20, .664), (s * (x + .008), -.325, .650)]
        p.sweep(arm, [(.060, .045), (.066, .042), (.078, .042), (.086, .046)], "Roble", c=.012, hew=.0015, seg=.08)
        p.beam((s * x, -.262, .13), (s * x, .262, .13), .036, .055, "Roble", c=.008); p.box((s * x, 0, .375), (.040, .46, .085), "Roble", 1, c=.008)
        p.sheet(lambda u, v, s=s: (s * (x + .002), -.225 + .455 * u, .478 + .165 * v), 3, 2, pad, thick=.020)
    p.beam((-x, 0, .13), (x, 0, .13), .055, .036, "Roble", c=.008)
    for y in (-.262, .255): p.box((0, y, .375), (W - .11, .042, .085), "Roble", 0, c=.008)
    if grand: p.push(at(0, -.286, .375)); p.prism([(-.20, .035), (-.20, -.03), (-.09, -.045), (0, -.085), (.09, -.045), (.20, -.03), (.20, .035)], .014, "RobleOscuro", c=.005); p.pop()
    p.label = "asiento"; hw = W / 2 - .035
    p.box((0, -.02, .418), (W - .05, .56, .016), "RobleOscuro", 0, c=.004)
    def seat(u, v): a, b = 2 * u - 1, 2 * v - 1; q = max(0, (1 - a**8) * (1 - b**8)); return (a * (hw - .012), -.025 + b * .262, .426 + (SEAT + .012 - .426) * q ** .4 + .012 * q)
    p.sheet(seat, 14, 14, pad, thick=.006)
    for i in range(-5, 6): p.nail((i * hw * .185, -.2885, .427), (0, -1, 0), .008, "Laton")
    p.label = "respaldo"; z0, z1 = .53, H - .10; tilt = math.degrees(math.atan(.115))
    p.box((0, yb(z0) - .0, z0 - .03), (W - .10, .045, .06), "Roble", 0, c=.008)
    p.push(at(0, yb(z0), z0) @ rot("X", -tilt)); hh = (z1 - z0) / cos(math.radians(tilt)); pw = W / 2 - .062
    p.box((0, .008, hh / 2), (2 * pw + .02, .026, hh + .03), "RobleOscuro", 2, c=.004)
    def pad_(u, v):
        a, b = 2 * u - 1, 2 * v - 1; q = max(0, (1 - a**8) * (1 - b**8)); dim = 1.0
        if grand:
            for bx, bz in BUT: dim = min(dim, .35 + math.hypot((a * pw - bx) * 9, (v * hh - bz) * 9))
        return (a * (pw - .012), -.006 - .042 * q ** .4 * min(1, dim), v * (hh - .02) + .01)
    BUT = [(bx, bz * hh) for bz, row in ((.25, (-.11, .11)), (.45, (-.18, 0, .18)), (.65, (-.11, .11)), (.84, (-.18, 0, .18))) for bx in row]
    p.sheet(pad_, 28, 36, pad, thick=.006)
    if grand:
        for bx, bz in BUT: p.nail((bx, -.024, bz), (0, -1, 0), .010, "Laton")
    for i in range(round(hh / .055)):
        for s in (-1, 1): p.nail((s * (pw - .006), -.007, .03 + i * .055), (0, -1, 0), .007, "Laton")
    N = 14; base = hh - .005; hgt = .20 if grand else .085; xs = [(-1 + 2 * i / N) * (W / 2 - .062) for i in range(N + 1)]
    crown = lambda t: .055 + hgt * (1 - abs(t) ** 1.5) * (1 if grand else .8)
    p.prism([(q, base) for q in xs] + [(q, base + crown(q / xs[-1])) for q in xs[::-1]], .046, "Roble", c=.010, hew=.002)
    if grand:
        p.push(at(0, -.030, base + .125)); s = .15; p.prism([((a - .5) * s, (.5 - b) * s * 1.2) for a, b in TF.shield()][::-1], .022, "Escudo", c=.004, fit=True); p.pop()
    p.pop(); return p


def escritorio(seed=1):
    p = Piece("EscritorioJefe", seed); L, W, H = 2.3, 1.05, .78; t = .06; px, pw = .84, .52
    p.label = "tabla"
    for s in (-1, 1): p.box((0, s * (W/2 - .07), H - t/2), (L - .28, .14, t), "RobleOscuro", 0, c=.014, hew=.0015); p.box((s * (L/2 - .07), 0, H - t/2), (.14, W, t), "RobleOscuro", 1, c=.014, hew=.0015)
    p.box((0, 0, H - t/2 - .001), (L - .285, W - .285, t - .004), "Roble", 0, c=.002)
    p.sheet(lambda u, v: ((u - .5) * (L - .34), (v - .5) * (W - .34), H - .001), 2, 2, "CueroVerde", thick=.004)
    for sx in (-1, 1):
        for sy in (-1, 1): # brass corners
            o = [(0, 0), (.13, 0), (.105, .028), (.05, .05), (.028, .105), (0, .13)]; pts = [(sx * (L/2 + .002 - a), sy * (W/2 + .002 - b)) for a, b in o]
            p.push(at(0, 0, H + .001) @ rot("X", -90)); q = [(a, -b) for a, b in pts]; q = q if sx * sy < 0 else q[::-1]; ar = sum(q[i-1][0] * q[i][1] - q[i][0] * q[i-1][1] for i in range(6)); p.prism(q if ar > 0 else q[::-1], .006, "Laton", c=.0015); p.pop()
    p.label = "cajonera"
    for s in (-1, 1):
        X = s * px; p.box((X, 0, .035), (pw + .04, W - .10, .07), "RobleOscuro", 0, c=.012); p.box((X, 0, .705), (pw + .03, W - .11, .03), "RobleOscuro", 0, c=.010)
        p.box((X, .012, .385), (pw - .05, W - .19, .62), "RobleOscuro", 2, c=.004)
        for a in (-1, 1):
            for b in (-1, 1): p.box((X + a * (pw/2 - .025), b * (W/2 - .085), .38), (.05, .05, .64), "Roble", 2, c=.009)
        for k in range(3): # drawers open towards the chair (+Y)
            z = .185 + k * .200; y = W/2 - .085; p.push(at(X, y, z)); p.box((0, 0, 0), (pw - .11, .035, .180), "Roble", 0, c=.007); p.box((0, .012, 0), (pw - .19, .03, .110), "RobleClaro", 0, c=.012, tone=.8)
            p.lathe([(.032, 0), (.034, .006), (.012, .011), (.003, .012)], "Laton", n=16, m=at(0, .027, .012) @ rot("X", -90)); N = 10
            p.sweep([(.030 * cos(pi + pi * i / N), .037, .012 + .030 * sin(pi + pi * i / N)) for i in range(N + 1)], (.007, .007), "Laton", up=(0, 1, 0), n=6, seg=0); p.pop()
        for a in (-1, 1): # side panels
            p.box((X + a * (pw/2 - .022), 0, .38), (.026, W - .30, .50), "Roble", 2, c=.012)
    # visitor side: raised panels and the guild's shield
    y = -(W/2 - .085)
    p.box((0, y, .385), (L - .22, .030, .62), "RobleOscuro", 0, c=.004)
    for a, w in ((-.84, .40), (.84, .40), (-.42, .34), (.42, .34)): p.box((a, y - .014, .385), (w, .026, .50), "Roble", 2, c=.014)
    for a in (-.62, -.225, .225, .62): p.box((a, y - .016, .385), (.05, .034, .62), "RobleOscuro", 2, c=.007)
    p.push(at(0, y - .030, .40)); q = .30; p.prism([((a - .5) * q, (.5 - b) * q * 1.2) for a, b in TF.shield()][::-1], .03, "Escudo", c=.006, fit=True); p.pop()
    z = H + .003
    abierto(p, 0, .16, z, 180); pluma(p, .36, .20, z, 20)
    for i, (m, tt) in enumerate((("CueroAzul", 4), ("CueroRojo", -7), ("CueroVerde", 9))): libro(p, -.80, .14, z + i * .0448, turn=tt, mat=m)
    rollo(p, (.60, -.26, z + .018), (.98, -.16, z + .018)); rollo(p, (.62, -.20, z + .018), (.95, -.09, z + .018), seal=False); rollo(p, (.62, -.226, z + .046), (.97, -.128, z + .046))
    for i in range(5): t_ = p.rng.uniform(-6, 6); p.push(at(-.42, .20, z + .0009 + i * .0017) @ rot("Z", t_)); p.sheet(lambda u, v: ((u - .5) * .21, (v - .5) * .29, 0), 4, 4, "Notas", thick=.0016, uv=(.26, .01, .49, .24)); p.pop()
    farol(p, .92, .24, z, .32, w=14); bolsa(p, -.45, -.25, z, .9)
    p.label = "sello"; p.lathe([(.020, 0), (.022, .012), (.010, .02), (.012, .05), (.018, .068), (.008, .08), (.002, .081)], "Laton", n=12, m=at(.30, .02, z))
    return p


def barril(seed=1):
    p = Piece("Barril", seed); H, r0, r1 = .90, .262, .325; n = 18; p.label = "duela"
    R = lambda z: r0 + (r1 - r0) * (1 - ((z - H/2) / (H/2)) ** 2) ** .9
    for i in range(n):
        a = 2 * pi * (i + .5) / n; zs = [H * k / 8 for k in range(9)]; w = 2 * math.tan(pi / n)
        p.sweep([((R(z) - .013) * cos(a), (R(z) - .013) * sin(a), z) for z in zs], [(w * R(z) - .0015, .027) for z in zs], "Roble", up=(cos(a), sin(a), 0), c=.004, hew=.0015, seg=0, vary=.16)
    p.label = "tapa"
    for z in (.045, H - .045):
        for k in range(5):
            y = -.196 + k * .098; hw = math.sqrt(max(.01, (R(z) - .02) ** 2 - max(abs(y) - .0, 0) ** 2)) - .012; p.box((0, y, z), (2 * hw, .095, .022), "Roble", 0, c=.004, vary=.14)
    p.label = "aro"
    for z, w in ((.055, .045), (.235, .035), (H - .235, .035), (H - .055, .045)):
        p.hoop((0, 0, z), R(z) * 1.0154 + .001, w, .005, "Hierro", 36)
        for k in range(2): p.nail(((R(z) * 1.0154 + .0055) * cos(.12 * k), (R(z) * 1.0154 + .0055) * sin(.12 * k), z), (1, .12 * k, 0), .007)
    return p


def caja(seed=1, s=.52):
    p = Piece("Caja", seed); h = s * .82; n = 4; e = .022; p.label = "caja"
    for f in range(4):
        p.push(rot("Z", 90 * f))
        for k in range(n): z = .03 + (h - .05) * (k + .5) / n; p.box((0, -s/2 + e, z), (s - 2 * e - .002, .018, (h - .05) / n - .004), "Roble", 0, c=.004, hew=.0015, vary=.15)
        for a in (-1, 1): p.box((a * (s/2 - .035) , -s/2 + .006, h/2), (.066 if a > 0 else .054, .018, h), "RobleOscuro", 2, c=.004, hew=.001); [p.nail((a * (s/2 - .035), -s/2 - .003, .06 + k * (h - .12) / 2), (0, -1, 0), .007) for k in range(3)]
        p.pop()
    for k in range(4): p.box((0, -s/2 + s * (k + .5) / 4, h - .0115), (s - .012, s / 4 - .005, .020), "Roble", 0, c=.004, hew=.0015, vary=.15)
    p.box((0, 0, .03), (s - .05, s - .05, .02), "Roble", 0)
    return p


def mesita(seed=1):
    p = Piece("Mesita", seed); p.label = "tabla"; N = 32
    for k in range(4):
        a, b = -.30 + k * .15 + .002, -.30 + (k + 1) * .15 - .002; pts = [(math.sqrt(max(0, .09 - q * q)), q) for q in [a + (b - a) * i / 6 for i in range(7)]]
        o = [(x, y) for x, y in pts if x > .004] + [(-x, y) for x, y in pts[::-1] if x > .004]
        p.push(at(0, 0, .48) @ rot("X", -90)); p.prism([(x, -y) for x, y in o][::-1], .04, "Roble", c=.006, vary=.13); p.pop()
    p.hoop((0, 0, .48), .2985, .026, .004, "Hierro", 32)
    for y in (-.13, .13): p.box((0, y, .447), (.46, .05, .028), "RobleOscuro", 0, c=.005)
    p.label = "pata"
    for i in range(3):
        a = pi/2 + i * 2 * pi / 3; q = lambda r, z: (r * cos(a), r * sin(a), z); p.sweep([q(.235, 0), q(.18, .22), q(.13, .445)], [(.036, .036), (.042, .042), (.05, .05)], "RobleOscuro", up=(-sin(a), cos(a), 0), c=.008, hew=.0015, seg=.1)
        b = a + 2 * pi / 3; p.beam((.187 * cos(a), .187 * sin(a), .19), (.187 * cos(b), .187 * sin(b), .19), .022, .03, "Roble", c=.005)
    return p


def estanteria(seed=1, L=1.6, H=2.2, D=.38):
    """Contract archive: pigeonholes above, books and jars below. The back is flat against the wall at +Y."""
    p = Piece("Estanteria", seed); r = p.rng; p.label = "mueble"; cols = ["CueroRojo", "CueroAzul", "CueroVerde", "Cuero"]
    for s in (-1, 1): p.box((s * (L/2 - .025), 0, H/2), (.05, D, H), "RobleOscuro", 2, c=.009, hew=.002)
    n = 6
    for k in range(n): p.box((-L/2 + .05 + (L - .1) * (k + .5) / n, D/2 - .012, H/2), ((L - .1) / n - .003, .02, H - .06), "Roble", 2, c=.003, tone=.62, vary=.14)
    zs = [.10, .50, .92, 1.32, 1.72, H - .06]
    for z in zs: p.box((0, -.008, z), (L - .102, D - .03, .035), "Roble", 0, c=.006, hew=.0015)
    p.box((0, -.012, .045), (L - .10, D - .06, .075), "RobleOscuro", 0, c=.006)
    p.box((0, -.015, H + .005), (L + .08, D + .03, .05), "RobleOscuro", 0, c=.014); p.box((0, -.01, H + .045), (L + .03, D, .035), "Roble", 0, c=.010)
    z0, z1 = zs[4] + .0175, zs[5] - .0175; k = 6; cw = (L - .10) / k
    for i in range(1, k): p.box((-L/2 + .05 + cw * i, -.01, (z0 + z1) / 2), (.018, D - .05, z1 - z0 + .002), "Roble", 2, c=.004)
    for i in range(k):
        X = -L/2 + .05 + cw * (i + .5)
        for a in range(r.choice((3, 5, 6))):
            q, row = a % 3, a // 3; p.push(at(0, 0, 0)); rollo(p, (X + (q - 1) * .062 + (.02 if row else 0), -.165 + r.uniform(0, .03), z0 + .024 + row * .044), (X + (q - 1) * .062 + (.02 if row else 0), .14, z0 + .024 + row * .044), .024, r.random() < .6); p.pop()
        p.label = "mueble"; p.box((X, -D/2 + .012, zs[5] - .002), (.07, .008, .024), "Laton", 0, c=.002, hew=0)
    for lv in (1, 2, 3):
        z, X = zs[lv] + .0165, -L/2 + .062; end = L/2 - .062; gap = zs[lv + 1] - zs[lv] - .035
        while X < end - .06:
            if r.random() < .16 and X < end - .25:
                q = r.random()
                if q < .5:
                    m = "Ceramica" if q < .25 else "RobleClaro"; R = .055; p.label = "frasco"; p.lathe([(R * .8, 0), (R, .02), (R * 1.05, .09), (R * .6, .135), (R * .55, .15), (R * .72, .16), (R * .6, .162), (.004, .158)], m, n=16, m=at(X + R + .015, -.04, z)); X += 2 * R + .035
                else:
                    for j in range(3): libro(p, X + .11, -.03, z + j * .0408, .17, .22, .041, r.uniform(-6, 6), r.choice(cols))
                    X += .235
                continue
            t = r.uniform(.028, .058); h = min(gap - .03, r.uniform(.22, .32))
            if X + t > end: break
            libro(p, X + t/2, -.05 + r.uniform(-.012, .012), z, r.uniform(.17, .20), h, t, 0, r.choice(cols), True); X += t + .0025
    for i, X in enumerate((-.47, .05, .52)): # baskets of parchment and a small chest below
        p.label = "caja"; w = .40; z = zs[0] + .0175
        for a in (-1, 1): p.box((X + a * w/2, -.02, z + .10), (.02, .29, .20), "Roble", 1, c=.005); p.box((X, -.02 + a * .14, z + .10), (w, .02, .20), "Roble", 0, c=.005)
        p.box((X, -.02, z + .012), (w, .28, .02), "Roble", 0); p.box((X, -.172, z + .12), (.11, .008, .055), "Laton", 0, c=.002, hew=0)
        for a in range(5): rollo(p, (X - .15 + a * .075, -.04, z + .020), (X - .13 + a * .068, -.02 + .02 * (a % 2), z + .27 + .02 * (a % 3)), .022, a % 2 == 0)
    return p


def nota(p, x, z, w, cell, tilt=0, curl=.018, y=-.0):
    """A notice pinned to a board whose face is at y."""
    p.label = "nota"; i, j = cell % 4, cell // 4; u0, v0 = i / 4, 1 - (j + 1) / 4
    p.push(at(x, y - .003, z) @ rot("Y", tilt))
    p.sheet(lambda u, v: ((u - .5) * w, -curl * (max(0, .55 - v) ** 2 * 3.2 + (abs(u - .5) * 2) ** 3 * .35 * (1 - v)), (v - 1) * w * 1.12 + .02), 6, 7, "Notas", thick=.0012, uv=(u0 + .004, v0 + .004, u0 + .246, v0 + .246))
    p.nail((0, -.001, 0), (0, -1, 0), .009, p.rng.choice(("Laton", "Hierro", "Lacre"))); p.pop()


def tablon(seed=3, L=3.8):
    """Mission board: back on y = 0, faces -Y, lower edge at 0.78 m. Hangs on any plain wall, clear of its posts and stone skirting: a shallow case behind it reaches the wall."""
    p = Piece("TablonMisiones", seed); r = p.rng; z0, z1 = .78, 2.62; p.label = "marco"
    n = 7; h = (z1 - z0 - .10) / n
    for k in range(n): p.box((0, -.045, z0 + .05 + h * (k + .5)), (L - .14, .04, h - .005), "Roble", 0, c=.006, hew=.002, seg=.3, tone=.74, vary=.13)
    for s in (-1, 1):
        p.box((s * (L/2 - .06), -.07, (z0 + z1) / 2 + .02), (.13, .14, z1 - z0 + .22), "VigaOscura", 2, c=.016, hew=.004); p.box((s * (L/2 - .42), -.055, z0 - .06), (.12, .11, .13), "RobleOscuro", 2, c=.02)
        for z in (z0 + .06, z1 - .06): # iron straps
            p.box((s * (L/2 - .16), -.146, z), (.34, .010, .055), "Hierro", 0, c=.003, hew=.0005); [p.nail((s * (L/2 - q), -.151, z), (0, -1, 0), .010) for q in (.03, .10, .29)]
    for z in (z0, z1): p.box((0, -.075, z), (L - .12, .13, .12), "VigaOscura", 0, c=.014, hew=.004)
    x2 = L/2 - .13; cols = 3 # rank columns
    for i in range(1, 3): p.box((-x2 + 2 * x2 * i / 3, -.078, (z0 + z1) / 2), (.045, .03, z1 - z0 - .12), "RobleOscuro", 2, c=.007)
    for i, s in enumerate(("F · E", "D · C", "B · A · S")):
        X = -x2 + 2 * x2 * (i + .5) / 3; p.push(at(X, -.080, z1 - .135)); p.prism([(-.24, -.045), (.24, -.045), (.27, 0), (.24, .045), (-.24, .045), (-.27, 0)], .03, "RobleOscuro", c=.006); p.pop(); p.text(s, .078, .010, "Pintura", at(X, -.098, z1 - .135))
    import distribucion as D; p.label = "cajon"; back = D.POST - D.TIMBER - .001; low = 1.13   # just over the 1.10 m skirting
    for s in (-1, 1): p.box((s * (L/2 - .06), back / 2 - .01, (low + 3.0) / 2), (.10, back + .02, 3.0 - low), "RobleOscuro", 2, c=.008, hew=0); p.box((s * (L/2 - .06), .010, (z0 + low) / 2), (.10, .050, low - z0 + .06), "RobleOscuro", 2, c=.006, hew=0)
    p.box((0, back / 2 - .01, 3.0), (L + .06, back + .02, .08), "VigaOscura", 0, c=.008, hew=0)
    # little roof on brackets with its title
    p.label = "techito"
    for s in (-1, 1):
        X = s * (L/2 - .06); p.push(at(X, 0, 0) @ rot("Z", 90)); p.prism([(-.0, 2.70), (-.0, 2.98), (-.05, 2.98), (-.36, 2.86), (-.36, 2.80), (-.12, 2.76), (-.07, 2.70)], .08, "VigaOscura", c=.010); p.pop()
    m = 24; w = (L + .28) / m
    for row in range(3):
        for k in range(m + (row % 2)):
            X = -(L + .28) / 2 + w * (k + .5 - .5 * (row % 2)); ww = w
            if row % 2 and k in (0, m): X += w * .25 * (1 if k == 0 else -1); ww = w / 2
            a = .02 + (2 - row) * .135; y0, y1 = a + .0, a + .165; zz = lambda y: 3.045 - y * .39 + .010
            p.sweep([(X, -y0, zz(y0) + .000), (X, -y1, zz(y1) + .016)], (ww - .006, .016), "RobleOscuro", c=.005, hew=.0015, seg=.09, vary=.22)
    p.box((0, -.03, 3.0), (L + .1, .06, .09), "VigaOscura", 0, c=.008)
    p.box((0, -.335, 2.875), (L + .1, .05, .05), "VigaOscura", 0, c=.008)
    p.push(at(0, -.150, 2.80)); p.prism([(-1.0, -.105), (-.93, -.125), (.93, -.125), (1.0, -.105), (1.0, .08), (.93, .105), (-.93, .105), (-1.0, .08)], .045, "Roble", c=.010, hew=.003); p.pop()
    p.box((0, -.085, 2.79), (1.6, .10, .10), "VigaOscura", 0); p.text("MISIONES", .19, .016, "Pintura", at(0, -.180, 2.79))
    y = -.065
    grid = [[(0, 1.0), (1, -3), (6, 4), (10, -2), (2, 2), (4, -4), (12, 3)], [(3, -2), (8, 3), (5, 0), (11, -3)], [(7, 2), (9, -1), (15, 1)]]
    for i, cells in enumerate(grid):
        x0 = -x2 + 2 * x2 * i / 3 + .03; cw = 2 * x2 / 3 - .06
        if i == 0: spots = [(.16, 2.33, .27), (.50, 2.36, .29), (.86, 2.31, .27), (.20, 1.94, .28), (.56, 1.96, .27), (.88, 1.90, .28), (.36, 1.52, .29)]
        elif i == 1: spots = [(.24, 2.33, .36), (.73, 2.36, .34), (.27, 1.80, .37), (.75, 1.83, .36)]
        else: spots = [(.24, 2.34, .38), (.66, 2.36, .58), (.27, 1.70, .42)]
        for (cell, tilt), (fx, z, w) in zip(cells, spots): nota(p, x0 + cw * fx, z, w, cell, tilt + r.uniform(-1.5, 1.5), y=y)
    # stubs of torn-off notices, and a dagger holding the dragon's
    for X, z in ((-.95, 1.42), (.32, 1.25), (1.45, 1.40), (-1.5, 1.12)): p.push(at(X, y - .002, z)); p.prism([(-.05, -.02), (-.01, -.045), (.02, -.015), (.055, -.03), (.055, .02), (-.05, .02)], .002, "Papel", c=.0005); p.nail((0, -.001, .008), (0, -1, 0), .008); p.pop()
    X = -x2 + 2 * x2 * 2 / 3 + .03 + (2 * x2 / 3 - .06) * .66; p.label = "daga"; p.push(at(X, y, 2.36) @ rot("X", 14))
    p.sweep([(0, .02, 0), (0, -.115, 0)], [(.004, .012), (.006, .034)], "Acero", up=(0, 0, 1), c=.002, seg=0); p.sweep([(0, -.118, -.055), (0, -.118, .055)], (.014, .014), "Laton", up=(0, 1, 0), c=.004, seg=0)
    p.sweep([(0, -.12, 0), (0, -.205, 0)], (.022, .022), "Cuero", n=8, seg=0); p.lathe([(.008, 0), (.018, .008), (.017, .018), (.003, .024)], "Laton", n=10, m=at(0, -.203, 0) @ rot("X", 90)); p.pop()
    for s in (-1, 1): # lanterns on iron arms from the side posts
        X = s * (L/2 - .06); p.label = "farol"; p.sweep([(X, -.13, 2.50), (X, -.30, 2.52), (X, -.37, 2.50), (X, -.402, 2.463), (X, -.436, 2.4625), (X, -.452, 2.476)], (.016, .016), "Hierro", up=(1, 0, 0), c=.003, seg=.05); p.sweep([(X, -.135, 2.36), (X, -.24, 2.41), (X, -.31, 2.515)], (.012, .012), "Hierro", up=(1, 0, 0), c=.002, seg=.05)
        farol(p, X, -.42, 2.475, .30, hang=True, w=20)
    return p


def frasco(p, x, y, z, mat="PocionRoja", s=1.0):
    """Corked potion bottle."""
    p.label = "frasco"; p.lathe([(.022 * s, 0), (.034 * s, .008 * s), (.036 * s, .040 * s), (.026 * s, .068 * s), (.012 * s, .082 * s), (.012 * s, .108 * s), (.016 * s, .112 * s), (.004, .113 * s)], mat, n=16, m=at(x, y, z)); p.lathe([(.011 * s, .100 * s), (.012 * s, .126 * s), (.003, .128 * s)], "RobleClaro", n=10, m=at(x, y, z))


def lingote(p, x, y, z, turn=0, mat="Acero"):
    p.label = "lingote"
    p.push(at(x, y, z) @ rot("Z", turn)); p.box((0, 0, .020), (.15, .062, .040), mat, 0, c=.010, hew=0); p.pop()


SURTIDO = float(os.environ.get("SURTIDO", "1"))   # how full the shop's shelves are: the game shows each product's stock like this
GENEROS = ("pocion", "trigo", "madera", "tela", "bolsa", "antorcha", "hierro", "cuero", "agua", "piedra", "remedio", "laton")


def surtido(p, kind, x, y, z, full=1.0):
    """One product of the shop on its half of a shelf, up to four pieces; `full` 0 to 1 is its stock."""
    n = math.ceil(4 * full - 1e-6); X = [x + (a - 1.5) * .082 for a in range(4)]; p.label = kind
    for a in range(n):
        if kind in ("pocion", "agua", "remedio"): frasco(p, X[a], y, z, {"pocion": "PocionRoja", "agua": "PocionAzul", "remedio": "PocionVerde"}[kind], 1.15)
        elif kind == "trigo": p.lathe([(.026, 0), (.024, .03), (.015, .085), (.024, .13), (.038, .175), (.030, .205), (.006, .212)], "Cuerda", n=14, wob=.3, tone=1.35, m=at(X[a], y, z)); p.hoop((X[a], y, z + .085), .017, .010, .005, "Cuero", 12)
        elif kind == "bolsa": bolsa(p, X[a], y, z, .56)
        elif kind == "antorcha": p.lathe([(.011, 0), (.013, .145), (.012, .15)], "RobleClaro", n=8, m=at(X[a], y, z)); p.lathe([(.013, .13), (.026, .15), (.028, .19), (.016, .215), (.004, .218)], "Lino", n=12, wob=.2, tone=.55, m=at(X[a], y, z))
        else:   # lying, two rows
            b, u = a % 2, a // 2; q = x + (b - .5) * .165
            if kind in ("hierro", "laton"): lingote(p, q, y, z + .040 * u, 0, "Acero" if kind == "hierro" else "Laton"); p.label = kind
            elif kind == "piedra": p.stone((q, y, z + .035 + .07 * u), (.13, .10, .068), "PiedraOscura", c=.014, rough=.004, tone=1.7)
            elif kind == "madera": p.box((x, y - .029 + .058 * b, z + .024 + .0485 * u), (.32, .054, .048), "RobleClaro", 0, c=.005)
            else: p.box((q, y, z + .023 + .0465 * u), (.15, .105, .046), {"tela": ("CueroAzul", "Lino", "CueroRojo", "Lino")[a], "cuero": "Cuero"}[kind], 0, c=.018)


def mercaderia(p, X, H, wide=True, level=3):
    """What the shop end shows on its top: a stepped rack of potions, ingots, cloth, the scales by the clerk."""
    if level > 1: p.label = "gradas"
    for y, z, h in ((-.10, .035, .07), (.02, .075, .15)) if level > 1 else (): p.box((X + (.55 if wide else .30), y, H + z), (.78 if wide else .56, .118, h), "RobleOscuro", 0, c=.006)
    for i in range((7 if wide else 5) if level > 1 else 0): frasco(p, X + (.22 if wide else .08) + i * .11, -.10, H + .070, ("PocionRoja", "PocionAzul", "PocionVerde")[i % 3], .95)
    for i in range((6 if wide else 4) if level > 1 else 0): frasco(p, X + (.26 if wide else .126) + i * .116, .02, H + .150, ("PocionAzul", "PocionVerde", "PocionRoja")[i % 3], 1.15)
    for i, (dx, dy, t) in enumerate(((-.40, -.20, 8), (-.40, -.125, 5), (-.23, -.17, -80))): lingote(p, X + dx, dy, H, t, ("Acero", "Acero", "Laton")[i])
    lingote(p, X - .40, -.163, H + .040, 7); bolsa(p, X - .72, .16, H, 1.1); bolsa(p, X - .56, .20, H, .9)


def mostrador(seed=2, L=5.8, W=.80, H=1.05, bays=6, short=False, shop=0, level=3):
    """Reception counter: panelled front to -Y, open shelves and drawers to the staff's side (+Y). The last `shop` bays, on the
    customer's right, are the shop (`level`: plain oak, carved diamonds, brass and crest): same body and same top, with goods on show in the front instead of closed panels."""
    p = Piece("Mostrador", seed); t = .07; p.label = "zocalo"; r = p.rng
    n = round(L * 1.9); x = -L/2 + .04; ws = [r.uniform(.8, 1.2) for _ in range(n)]; k = (L - .08) / sum(ws)
    for w in ws: p.stone((x + w * k / 2, -.02, .07), (w * k - .006, W - .10, .14), "PiedraOscura", c=.012, rough=.004, tone=1.5); x += w * k
    p.label = "cuerpo"; f = -W/2 + .10; bw = (L - .16) / bays
    sw = shop * bw; mid = -sw / 2; cx = L/2 - .08 - sw / 2   # middle of the missions end and of the shop end
    p.box((mid, f + .035, .55), (L - .16 - sw, .03, .84), "RobleOscuro", 0, c=.003, tone=.8)
    if shop: p.box((cx, f + .118, .55), (sw, .02, .84), "RobleOscuro", 0, c=.003, tone=.6)
    for z, h in ((.185, .09), (.925, .11)): p.box((0, f + .005, z), (L - .10, .07, h), "RobleOscuro", 0, c=.010, hew=.0015)
    for i in range(bays + 1):
        X = -L/2 + .08 + bw * i; p.box((X, f - .012, .555), (.105, .085, .83), "RobleOscuro", 2, c=.012, hew=.0015); p.box((X, f - .058, .555), (.05, .014, .52), "Roble", 2, c=.006)
        for z in (.215, .895): p.push(at(X, f - .054, z)); p.prism([(0, -.038), (.038, 0), (0, .038), (-.038, 0)], .022, ("Hierro", "Hierro", "Laton")[level - 1], c=.006); p.pop()
        # curved bracket under the overhang
        p.push(at(X, 0, 0) @ rot("Z", 90)); p.prism([(f - .05, .80), (f - .05, .978), (f - .115, .978), (f - .112, .945), (f - .085, .90), (f - .066, .85)], .06, "RobleOscuro", c=.006); p.pop()
    for i in range(bays):
        X = -L/2 + .08 + bw * (i + .5)
        for sx in (-1, 1): p.box((X + sx * (bw/2 - .085), f + .008, .555), (.055, .045, .66), "Roble", 2, c=.008)
        for z in (.255, .855): p.box((X, f + .008, z), (bw - .11, .045, .055), "Roble", 0, c=.008)
        if i >= bays - shop:   # goods behind the frame, two shelves
            for z in (.262, .560): p.box((X, f + .052, z), (bw - .09, .125, .024), "Roble", 0, c=.003, tone=.9)
            for a in range(4): surtido(p, GENEROS[(4 * (i - bays + shop) + a) % len(GENEROS)], X + (a % 2 - .5) * .36, f + .050, (.572, .274)[a // 2], SURTIDO)
            continue
        p.box((X, f + .010, .555), (bw - .27, .04, .52), "Roble", 2, c=.022, tone=.9)
        if i % 2 == 1 or i in (2,): pass
        if level == 1: continue
        p.push(at(X, f - .016, .555))
        if i in ((bays - shop) // 2 - 1, (bays - shop) // 2) and level == 3 and not short: p.pop(); continue
        p.prism([(0, -.15), (.10, 0), (0, .15), (-.10, 0)], .022, "RobleOscuro", c=.007); p.prism([(0, -.075), (.05, 0), (0, .075), (-.05, 0)], .040, "Laton" if level == 3 else "Roble", c=.007); p.pop()
    for X, m in ((mid, "Escudo"),) if level == 3 and not short else (): # the crest over the middle post
        q = .40; p.push(at(X, f - .072, .565)); p.prism([((a - .5) * q, (.5 - b) * q * 1.2) for a, b in TF.shield()][::-1], .035, m, c=.008, fit=True); p.pop()
    for s in (-1, 1): p.box((s * (L/2 - .06), .02, .555), (.05, W - .20, .83), "Roble", 2, c=.008); [p.box((s * (L/2 - .035), .02 + a * .15, .555), (.03, .22, .56), "RobleOscuro", 2, c=.012) for a in (-1, 1)]
    # staff side
    for z in (.20, .55): p.box((0, .06, z), (L - .16, .46, .03), "Roble", 0, c=.004, tone=.85)
    for i in range(1, bays): p.box((-L/2 + .08 + bw * i, .06, .555), (.04, .46, .83), "Roble", 2, c=.005, tone=.85)
    for i in range(bays):
        X = -L/2 + .08 + bw * (i + .5); p.box((X, .285, .875), (bw - .038, .03, .17), "Roble", 0, c=.008); p.box((X, .299, .875), (bw - .20, .016, .09), "RobleClaro", 0, c=.008, tone=.8); p.lathe([(.012, 0), (.012, .012), (.022, .022), (.020, .032), (.003, .036)], "Laton", n=12, m=at(X, .306, .875) @ rot("X", -90))
        for a in range(r.randint(2, 5)): libro(p, X - .30 + a * .055, .05, .565, .19, r.uniform(.2, .26), .045, 0, r.choice(("CueroRojo", "CueroAzul", "CueroVerde", "Cuero")), True)
        if i % 2: bolsa(p, X + .2, .1, .565, 1.1)
    # top: three thick boards, iron ends, brass rail
    p.label = "tapa"; z = H - t/2; bwid = W / 3
    for k in range(3): p.box((0, -W/2 + bwid * (k + .5), z), (L - .02, bwid - .003, t), "Roble", 0, c=.013, hew=.003, seg=.3, vary=.09)
    for s in (-1, 1):
        for X in (s * (L/2 - .03),): p.box((X, 0, H - t/2), (.07, W + .012, t + .010), "Hierro", 1, c=.006); p.label = "clavo"; [p.nail((X, q, H + .005), (0, 0, 1), .012) for q in (-.3, 0, .3)]; p.label = "tapa"
    # what the clerks use
    if short:  # a stretch of it, for the style sample
        abierto(p, .10, .08, H, 180, .46, .32); pluma(p, .47, .10, H, 25); farol(p, -.98, .02, H, .40, w=26); jarra(p, -.62, .16, H, 150); bolsa(p, .98, -.06, H, 1.15); p.label = "campanilla"
        p.lathe([(.055, 0), (.055, .010), (.045, .014), (.047, .018), (.045, .035), (.032, .055), (.010, .063), (.010, .072), (.014, .078), (.003, .086)], "Laton", n=22, m=at(-.38, -.14, H)); return p
    if shop: mercaderia(p, cx, H, shop > 2, level); farol(p, cx + sw / 2 - .16, .16, H, .40, w=26)
    for k in range((bays - shop) // 2):   # every mission window has its own things: lamp, book, pen, bell
        X = -L/2 + .08 + bw * (2 * k + 1); farol(p, X - .70, .10, H, .40, w=26); abierto(p, X + .04, .12, H, 180, .46, .32); pluma(p, X + .41, .14, H, 25)
        p.label = "campanilla"; p.lathe([(.055, 0), (.055, .010), (.045, .014), (.047, .018), (.045, .035), (.032, .055), (.010, .063), (.010, .072), (.014, .078), (.003, .086)], "Laton", n=22, m=at(X - .36, -.13, H))
        if k % 3 == 0: jarra(p, X - .46, .24, H, 140)
        if k % 3 == 1:
            for i in range(7): t_ = r.uniform(-7, 7); p.label = "papeles"; p.push(at(X + .66, .05, H + .0009 + i * .0017) @ rot("Z", t_)); p.sheet(lambda u, v: ((u - .5) * .24, (v - .5) * .27, 0), 4, 4, "Notas", thick=.0016, uv=((.504, .254, .746, .496), (.504, .004, .746, .246))[i % 2]); p.pop()
        else: p.label = "sello"; p.lathe([(.022, 0), (.024, .014), (.011, .024), (.013, .055), (.02, .075), (.009, .088), (.002, .09)], "Laton", n=12, m=at(X + .62, .14, H)); p.lathe([(.02, 0), (.026, .003), (.022, .007), (.003, .006)], "Lacre", n=12, wob=.3, m=at(X + .54, .17, H))
        if k % 3 == 2: rollo(p, (X + .58, -.10, H + .022), (X + .82, -.02, H + .022), .022); rollo(p, (X + .60, -.045, H + .022), (X + .80, .05, H + .022), .022)
    # scales with coins
    p.label = "balanza"; p.push(at(cx - .62, .19, H)); p.lathe([(.08, 0), (.085, .008), (.04, .022), (.012, .035), (.010, .30), (.018, .315), (.006, .345), (.002, .35)], "Laton", n=18)
    p.sweep([(-.19, 0, .285), (0, 0, .305), (.19, 0, .305)], [(.008, .010), (.012, .018), (.008, .010)], "Laton", c=.002, seg=0)
    for s, zz in ((-1, .06), (1, .08)):
        top = .285 if s < 0 else .305; p.lathe([(.02, 0), (.055, .012), (.066, .026), (.062, .026), (.045, .014), (.003, .010)], "Laton", n=18, m=at(s * .19, 0, zz))
        for a in range(3): q = a * 2 * pi / 3; p.sweep([(s * .19 + .063 * cos(q), .063 * sin(q), zz + .024), (s * .19, 0, top)], (.0025, .0025), "Hierro", n=4, seg=0)
    for k in range(6): p.lathe([(.014, 0), (.0145, .001), (.0135, .0035), (.002, .0036)], "Laton", n=10, m=at(-.19 + .018 * cos(k * 1.3), .018 * sin(k * 1.3), .072 + .0036 * (k // 2)))
    p.pop()
    return p


def portico(seed=1, L=6.1, split=None, level=3):
    """Free-standing beam over the counter's front: two carved posts, sign RECEPCION, pennons. Stands beside the counter's ends."""
    p = Piece("PorticoMostrador", seed); H = 3.05
    def sign(word, X, z, up):   # board on two chains
        w = .66 if word == "MISIONES" else .54; p.label = "cartel"; p.push(at(X, 0, z)); p.prism([(-w, -.13), (w, -.13), (w + .05, -.07), (w + .05, .07), (w, .13), (-w, .13), (-w - .05, .07), (-w - .05, -.07)], .05, "Roble", c=.012, hew=.003); p.pop(); p.text(word, .165, .016, "Pintura", at(X, -.029, z))
        for s in (-1, 1): p.sweep([(X + s * w * .8, 0, z + .115), (X + s * w * .8, 0, up)], (.011, .011), "Hierro", up=(1, 0, 0), n=6, seg=0)
    if level == 1:   # first counter: a signpost on its top, no canopy
        z0 = 1.052; p.label = "poste"; p.box((split, 0, z0 + .72), (.12, .12, 1.44), "VigaOscura", 2, c=.016, hew=.004, seg=.3); p.box((split, 0, z0 + .04), (.19, .19, .08), "RobleOscuro", 0, c=.012); p.box((split, 0, 2.40), (2.86, .09, .09), "VigaOscura", 0, c=.014, hew=.003, seg=.3)
        sign("MISIONES", split - .78, 2.12, 2.37); sign("TIENDA", split + .70, 2.12, 2.37); return p
    for s in (-1, 1):
        X = s * (L/2 - .02); p.label = "pie"; p.stone((X, 0, .14), (.34, .34, .28), "Piedra", c=.03); p.box((X, 0, .28 + (H - .28) / 2), (.20, .20, H - .28), "VigaOscura", 2, c=.022, hew=.006, seg=.3)
        N = 8; p.sweep([(X - s * (.10 + .66 * (1 - cos(i / N * pi / 2))), 0, 2.32 + .67 * sin(i / N * pi / 2)) for i in range(N + 1)], (.11, .13), "VigaOscura", up=(0, 1, 0), c=.014, hew=.004, seg=.2)
        for z in (2.42, 2.95): p.peg((X, -.10, z), (0, -1, 0), .015, .014)
    p.label = "dintel"; p.box((0, 0, H + .09), (L + .34, .24, .24), "VigaOscura", 0, c=.022, hew=.006, seg=.3)
    if level == 3: p.push(at(0, -.150, H + .10)); p.prism([(-1.25, -.19), (1.25, -.19), (1.33, -.12), (1.33, .13), (1.2, .20), (.5, .23), (0, .33), (-.5, .23), (-1.2, .20), (-1.33, .13), (-1.33, -.12)], .06, "Roble", c=.014, hew=.004); p.prism([(-1.20, -.155), (1.20, -.155), (1.20, .165), (-1.20, .165)], .075, "RobleOscuro", c=.006); p.pop()
    if level == 3: p.text("RECEPCIÓN", .27, .022, "Pintura", at(0, -.192, H + .10))
    for s in (-1, 1) if level == 3 else (): p.push(at(s * 1.27, -.182, H + .10)); p.prism([(0, -.05), (.04, 0), (0, .05), (-.04, 0)], .02, "Laton", c=.005); p.pop()
    if split is not None:   # a post on the counter's top marks where missions end and the shop begins; each end has its sign
        p.label = "poste"; z0 = 1.052; p.box((split, 0, z0 + (H - z0) / 2), (.15, .15, H - z0), "VigaOscura", 2, c=.018, hew=.004, seg=.3); p.box((split, 0, z0 + .05), (.21, .21, .10), "RobleOscuro", 0, c=.014)
        for s in (-1, 1): p.sweep([(split + s * (.06 + .44 * (1 - cos(i / 8 * pi / 2))), 0, 2.55 + .45 * sin(i / 8 * pi / 2)) for i in range(9)], (.08, .09), "VigaOscura", up=(0, 1, 0), c=.012, hew=.003, seg=.2)
        for word, a, b in (("MISIONES", -L/2, split), ("TIENDA", split, L/2)):
            sign(word, (a + b) / 2, 2.60, H - .01)
    for X in (-2.05, 2.05) if split is None else ((-L/2 + 1.15, split - .85) if level == 3 else (-L/2 + .95,)): # chains and lanterns
        p.label = "farol"; p.sweep([(X, 0, H - .02), (X, 0, H - .34)], (.010, .010), "Hierro", up=(1, 0, 0), n=6, seg=0); p.lathe([(.04, 0), (.045, .012), (.02, .022)], "Hierro", n=12, m=at(X, 0, H - .032)); farol(p, X, 0, H - .325, .42, hang=True, w=40)
    return p


def espada(p, m, L=.86, w=.05, jewel="CueroAzul"):
    """Sword with its point down: the guard at the origin."""
    p.label = "espada"; p.push(m)
    p.sweep([(0, 0, .006), (0, 0, -L * .8), (0, 0, -L)], [(w, .009), (w * .82, .008), (.006, .004)], "Acero", up=(0, 1, 0), c=.0035, seg=0, wear=.1); p.sweep([(0, 0, -.03), (0, 0, -L * .62)], (w * .22, .0105), "Hierro", up=(0, 1, 0), c=.002, seg=0, tone=2.2)
    p.sweep([(-.115, 0, -.012), (-.07, 0, .004), (0, 0, .008), (.07, 0, .004), (.115, 0, -.012)], [(.018, .024), (.020, .02), (.026, .028), (.020, .02), (.018, .024)], "Laton", up=(0, 0, 1), c=.005, seg=0)
    p.lathe([(.013, .018), (.017, .07), (.014, .15)], jewel, n=10); p.lathe([(.010, .148), (.024, .160), (.028, .178), (.020, .196), (.004, .204)], "Laton", n=14); p.pop()


def armero(seed=1, L=1.6):
    """Rack for visitors' weapons; back to the wall at +Y."""
    p = Piece("Armero", seed); p.label = "mueble"
    for s in (-1, 1):
        X = s * (L/2 - .05); p.push(at(X, 0, 0) @ rot("Z", 90)); p.prism([(-.22, 0), (.22, 0), (.22, .06), (.10, .09), (-.10, .09), (-.22, .06)], .09, "RobleOscuro", c=.010); p.pop(); p.box((X, .06, .72), (.08, .07, 1.28), "RobleOscuro", 2, c=.011, hew=.002)
        p.lathe([(.028, 0), (.040, .014), (.028, .034), (.036, .055), (.010, .080), (.002, .082)], "RobleOscuro", n=14, m=at(X, .06, 1.355))
    for z, d, y in ((1.02, .16, .0), (.20, .30, 0.0)): p.box((0, y, z), (L - .12, d, .05), "Roble", 0, c=.009, hew=.002)
    p.box((0, -.135, .245), (L - .14, .03, .055), "Roble", 0, c=.006); p.box((0, .06, 1.26), (L - .12, .04, .13), "Roble", 0, c=.010); p.text("DEJE AQUÍ SUS ARMAS", .066, .008, "Pintura", at(0, .037, 1.26))
    for i, X in enumerate((-.56, -.30, -.04)): espada(p, at(X, -.115, 1.038), (.80, .84, .76)[i], jewel=("CueroRojo", "CueroAzul", "Cuero")[i]); p.label = "mueble"; [p.sweep([(X + s * .04, -.07, 1.02), (X + s * .04, -.15, 1.02)], (.018, .03), "RobleOscuro", c=.004, seg=0) for s in (-1, 1)]
    p.label = "hacha"; p.sweep([(.30, -.105, .225), (.30, -.095, 1.45)], (.032, .032), "RobleClaro", up=(0, 1, 0), n=10, seg=.3, hew=.001); p.push(at(.30, -.096, 1.33)); p.prism([(-.05, -.04), (.05, -.05), (.17, -.13), (.205, 0), (.17, .13), (.05, .05), (-.05, .04), (-.12, 0)], .022, "Acero", c=.009, wear=.15); p.pop()
    p.label = "lanza"; p.sweep([(.52, -.105, .225), (.52, .03, 1.92)], (.028, .028), "RobleClaro", up=(0, 1, 0), n=10, seg=.3, hew=.001); p.sweep([(.52, .029, 1.90), (.52, .037, 2.0), (.52, .053, 2.20)], [(.03, .022), (.062, .014), (.004, .004)], "Acero", up=(0, 1, 0), c=.004, seg=0)
    return p


def buzon(seed=1):
    p = Piece("Buzon", seed); p.label = "mueble"; p.box((0, 0, .04), (.38, .34, .08), "RobleOscuro", 0, c=.014); p.box((0, 0, .46), (.11, .11, .78), "RobleOscuro", 2, c=.014, hew=.003)
    p.box((0, 0, .855), (.32, .26, .035), "RobleOscuro", 0, c=.008); p.box((0, 0, 1.06), (.40, .30, .38), "Roble", 0, c=.010, hew=.002)
    for s in (-1, 1): p.box((s * .185, -.0, 1.06), (.045, .315, .39), "RobleOscuro", 2, c=.008)
    p.push(rot("Z", 90)); p.prism([(-.20, 1.25), (.20, 1.25), (0, 1.40)], .40, "Roble", c=.004); p.pop()
    for s in (-1, 1): p.push(at(0, s * .106, 1.333) @ rot("X", -s * 37)); [p.box((-.165 + .11 * k, 0, 0), (.107, .30, .022), "RobleOscuro", 1, c=.005, vary=.18) for k in range(4)]; p.pop()
    p.box((0, 0, 1.432), (.46, .05, .04), "RobleOscuro", 0, c=.010)
    p.box((0, -.152, 1.15), (.24, .012, .05), "Laton", 0, c=.004); p.box((0, -.156, 1.15), (.19, .012, .018), "Carbon", 0, c=.001); p.text("CORREO", .055, .008, "Laton", at(0, -.154, 1.03))
    p.label = "carta"; p.push(at(.02, -.185, 1.158) @ rot("X", -72)); p.sheet(lambda u, v: ((u - .5) * .16, 0, (v - .5) * .11), 1, 1, "Papel", thick=.003, tone=1.1); p.pop()
    return p


def mapa(seed=1, L=1.7):
    p = Piece("MapaRegion", seed); h = L * .667; z = 1.35 + h / 2; p.label = "marco"
    p.box((0, -.012, z), (L, .02, h), "RobleOscuro", 0, c=.003); p.sheet(lambda u, v: ((u - .5) * (L - .10), -.031 - .006 * sin(u * 9) * sin(v * 4), z + (v - .5) * (h - .10)), 12, 8, "Mapa", thick=.002, uv=(0, 0, 1, 1))
    for s in (-1, 1): p.box((0, -.03, z + s * (h/2 - .02)), (L + .06, .055, .08), "RobleOscuro", 0, c=.012); p.box((s * (L/2 - .02), -.029, z), (.08, .05, h - .05), "RobleOscuro", 2, c=.012)
    for sx in (-1, 1):
        for sy in (-1, 1): p.push(at(sx * (L/2 - .02), -.060, z + sy * (h/2 - .02))); p.prism([(0, -.04), (.04, 0), (0, .04), (-.04, 0)], .016, "Laton", c=.004); p.pop()
    for u, v, m in ((.48, .47, "Lacre"), (.2, .43, "Laton"), (.66, .68, "Lacre")): p.nail(((u - .5) * (L - .1), -.031 - .006 * sin(u * 9) * sin(v * 4), z + (v - .5) * (h - .1)), (0, -1, 0), .013, m)
    return p


def lampara(seed=1, drop=1.6):
    """Wheel chandelier. Pivot at the top of its chain; hangs `drop` metres down to the wheel."""
    p = Piece("LamparaRueda", seed); R = .72; z = -drop; p.label = "rueda"; n = 8
    for i in range(n):
        a0, a1 = 2 * pi * i / n + .012, 2 * pi * (i + 1) / n - .012; q = [a0 + (a1 - a0) * k / 4 for k in range(5)]
        p.sweep([(R * cos(a), R * sin(a), z) for a in q], (.085, .070), "RobleOscuro", c=.010, hew=.002, seg=0, vary=.14)
    p.hoop((0, 0, z), R + .043, .045, .006, "Hierro", 48)
    for i in range(4): a = i * pi / 4; p.beam((-(R - .03) * cos(a), -(R - .03) * sin(a), z + (.0005 * i)), ((R - .03) * cos(a), (R - .03) * sin(a), z + .0005 * i), .05, .046, "Roble", c=.008, hew=.002)
    p.lathe([(.05, z - .09), (.085, z - .07), (.11, z - .03), (.11, z + .04), (.07, z + .07), (.03, z + .09)], "RobleOscuro", n=20); p.hoop((0, 0, z), .1095, .03, .005, "Hierro", 24)
    p.label = "vela"
    for i in range(n):
        a = 2 * pi * (i + .5) / n; x, y = R * cos(a), R * sin(a); p.lathe([(.018, 0), (.052, .012), (.060, .024), (.055, .025), (.02, .014)], "Hierro", n=14, m=at(x, y, z + .035)); p.candle((x, y, z + .045), .13, .022)
    p.lights.append(((0, 0, z + .32), 190, .35)); p.label = "cadena"
    def chain(a, b, ln=.075):
        a, b = Vector(a), Vector(b); d = b - a; k = max(1, round(d.length / (ln * .74))); u = d.normalized(); s0 = u.orthogonal().normalized(); t0 = u.cross(s0)
        for i in range(k):
            c = a + d * ((i + .5) / k); s = s0 if i % 2 else t0; hl, hw = d.length / k * .5 + .0036, .013; N = 10
            p.sweep([c + u * hl * cos(2 * pi * j / N) + s * hw * sin(2 * pi * j / N) for j in range(N + 1)], (.0075, .0075), "Hierro", up=u.cross(s), n=5, seg=0, caps=False)
    top = z + .78; p.hoop((0, 0, top), .05, .02, .010, "Hierro", 20)
    for i in range(4):
        a = pi / 8 + i * pi / 2 ; x, y = (R - .0) * cos(a), (R - .0) * sin(a); p.lathe([(.016, 0), (.02, .012), (.006, .02)], "Hierro", n=8, m=at(x, y, z + .034)); chain((x, y, z + .05), (.055 * cos(a), .055 * sin(a), top - .005))
    for a in (0, pi/2): p.beam((-.055 * cos(a), -.055 * sin(a), top), (.055 * cos(a), .055 * sin(a), top), .012, .012, "Hierro", c=.002, hew=0)
    chain((0, 0, top + .006), (0, 0, -.03)); p.lathe([(.02, -.035), (.055, -.02), (.06, 0)], "Hierro", n=14)
    return p


def farol_pared(seed=1):
    """Wall lantern: back on y = 0, pivot at the floor."""
    p = Piece("FarolPared", seed); p.label = "soporte"; z = 2.35
    p.push(at(0, -.012, z)); p.prism([(-.045, -.17), (0, -.21), (.045, -.17), (.045, .15), (0, .20), (-.045, .15)], .024, "Hierro", c=.006); p.pop()
    p.sweep([(0, -.02, z + .10), (0, -.12, z + .16), (0, -.21, z + .135), (0, -.248, z + .082), (0, -.285, z + .080), (0, -.302, z + .097)], (.018, .018), "Hierro", up=(1, 0, 0), c=.004, seg=.04); p.sweep([(0, -.02, z - .12), (0, -.10, z - .04), (0, -.17, z + .145)], (.014, .014), "Hierro", up=(1, 0, 0), c=.003, seg=.04)
    for q in (-.12, .12): p.nail((0, -.024, z + q), (0, -1, 0), .011)
    farol(p, 0, -.27, z + .095, .40, hang=True, w=42); return p


def estandarte(seed=1, w=.95, h=2.0):
    """Hanging banner: pivot at the middle of its pole."""
    p = Piece("Estandarte", seed); p.label = "vara"; p.sweep([(-w/2 - .09, 0, 0), (w/2 + .09, 0, 0)], (.04, .04), "RobleOscuro", up=(0, 0, 1), n=12, seg=.3)
    for s in (-1, 1): p.lathe([(.02, 0), (.032, .010), (.034, .03), (.016, .055), (.002, .062)], "Laton", n=12, m=at(s * (w/2 + .085), 0, 0) @ rot("Y", s * 90))
    p.label = "tela"
    f = lambda u, v: ((u - .5) * w * (1 - .012 * (1 - v)), .028 * sin(u * 11 + 1.0) * (1 - v) ** .7 + .010 * sin(u * 23) * (1 - v), -h * (1 - v) - (.20 * h * .5 * (1 - abs(2 * u - 1)) if v < .001 else .20 * h * .5 * (1 - abs(2 * u - 1)) * (1 - v)) + .022 * v)
    p.sheet(f, 24, 28, "Estandarte", thick=.005, uv=(0, 0, 1, 1))
    for i in range(5): X = (i - 2) * w * .235; p.hoop((0, 0, 0), .0215, .055, .006, "CueroAzul", 14, m=at(X, 0, 0) @ rot("Y", 90))
    return p


def alfombra(seed=1, W=2.0, L=9.4):
    p = Piece("AlfombraNave", seed); p.label = "alfombra"
    p.sheet(lambda u, v: ((u - .5) * W + .012 * sin(v * 17), (v - .5) * L, .0055 + .003 * (sin(v * 31) * sin(u * 5) + 1) * .5), 6, 40, "Alfombra", thick=.009, uv=(0, 0, 1, 1), vary=0)
    for s in (-1, 1):
        for i in range(60): X = -W/2 + W * (i + .5) / 60; p.sweep([(X, s * L/2, .005), (X + p.rng.uniform(-.008, .008), s * (L/2 + .06), .004)], (.012, .005), "Cuerda", c=.001, seg=0, tone=1.2)
    return p


def bandeja_mesa(seed, spots):
    """Mugs and plates of one table as a separate piece (pivot on the floor under the table)."""
    p = Piece("Vajilla", seed)
    for k, x, y, t in spots:
        if k == "jarra": jarra(p, x, y, TABLE, t)
        elif k == "plato": plato(p, x, y, TABLE)
        elif k == "vela": p.label = "vela"; p.lathe([(.05, 0), (.055, .006), (.02, .012), (.021, .03), (.012, .03)], "Hierro", n=16, m=at(x, y, TABLE)); p.candle((x, y, TABLE + .028), .11, .018); p.lights.append(((x, y, TABLE + .22), 7, .04))
        elif k == "mapa": p.label = "mapa"; p.push(at(x, y, TABLE + .0015) @ rot("Z", t)); p.sheet(lambda u, v: ((u - .5) * .60, (v - .5) * .40, .010 * (abs(2 * u - 1) ** 6)), 14, 1, "Mapa", thick=.0016, uv=(0, 0, 1, 1)); p.pop()
        elif k == "dados":
            p.label = "dados"
            for i in range(3): p.push(at(x + i * .035, y + .02 * (i % 2), TABLE + .009) @ rot("Z", i * 31)); p.box((0, 0, 0), (.018, .018, .018), "Lino", 0, c=.003, hew=0, tone=1.3); p.pop()
        elif k == "bolsa": bolsa(p, x, y, TABLE, .8)
        elif k == "jarron": p.label = "jarron"; p.lathe([(.05, 0), (.075, .02), (.085, .09), (.05, .16), (.045, .19), (.058, .205), (.05, .206), (.036, .18), (.003, .17)], "Ceramica", n=20, m=at(x, y, TABLE)); p.sweep([(x + .045, y, TABLE + .185), (x + .10, y, TABLE + .175), (x + .11, y, TABLE + .12), (x + .083, y, TABLE + .075)], (.018, .012), "Ceramica", up=(0, 1, 0), c=.004, seg=.02)
    return p


def separador(seed=1, L=1.9):
    """Queue rail: two turned posts on iron feet and a sagging rope. Runs along X."""
    p = Piece("SeparadorFila", seed); x = L/2 - .13
    for s in (-1, 1):
        p.label = "pie"; p.lathe([(.125, 0), (.13, .012), (.10, .028), (.035, .04), (.03, .06)], "Hierro", n=22, m=at(s * x, 0, 0)); p.lathe([(.026, .04), (.034, .10), (.024, .14), (.030, .42), (.024, .74), (.036, .78), (.036, .84), (.022, .87), (.040, .91), (.036, .945), (.004, .965)], "RobleOscuro", n=16, m=at(s * x, 0, 0)); p.hoop((s * x, 0, .81), .035, .03, .005, "Laton", 18)
    p.label = "cuerda"; N = 16; p.sweep([(-x + .038 + (2 * x - .076) * i / N, 0, .81 - .20 * (1 - (2 * i / N - 1) ** 2)) for i in range(N + 1)], (.034, .034), "CueroRojo", up=(0, 1, 0), n=8, seg=0, tone=1.2)
    return p
