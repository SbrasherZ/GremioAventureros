"""The Boss's hall, the town governor's: the game's office (12 x 9 m: half the reception's depth) in three levels.
SALA=1|2|3 ESTILO=A blender -b --factory-startup --python sala.py       -> salida/sala<SALA>.blend
blender -b salida/sala3.blend --python sala.py -- ver [view ...] [gente] [px=] [s=] [dir=]
Origin: middle of the wall with the great door (the reception's side); the hall runs to +Y, the throne at its end."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import almacen as A, distribucion as D, piezas, edificio as E, muebles as M, escena as S, luz, texturas_forma as TF
from piezas import Piece, at, rot
SALA = int(os.environ.get("SALA", "3")); W, L, IN = 9.0, 12.0, D.THICK / 2
TOP = 3.4 if SALA == 1 else 5.2; RIDGE = TOP + W / 2 * D.PITCH; CROWN = 7.80; E.TOP = D.WALL_TOP = TOP; D.RIDGE = RIDGE
COL_X, COL_Y, SPRING = 3.0, (3, 6, 9), 4.35
STEPS = {1: 0, 2: 1, 3: 3}[SALA]; RISE, DAIS_Y, DAIS_X = .15, 8.1, 2.6; UP = STEPS * RISE
DESK_Y = 9.6; CHAIR_Y = DESK_Y + .86
roof = lambda x: RIDGE - (RIDGE - TOP) * abs(x) / (W / 2)
crest = lambda q: [((a - .5) * q, (.5 - b) * q * 1.2) for a, b in TF.shield()][::-1]


def piso():
    p = Piece("PisoSala", 4); r = p.rng
    if SALA == 3:
        n, m = 12, 14
        for i in range(n):
            for j in range(m): p.box((-W/2 + W * (i + .5) / n, L * (j + .5) / m, -.02), (W / n - .005, L / m - .005, .04), ("Piedra", "PiedraOscura")[(i + j) % 2], 0, c=.004, hew=0, vary=.07, wear=.05, tone=(1.0, 1.25)[(i + j) % 2])
        return p
    n = 40
    for i in range(n):
        y = 0
        while y < L - .01: e = min(L, y + r.uniform(1.9, 3.4)); e = L if L - e < .7 else e; p.box((-W/2 + W * (i + .5) / n, (y + e) / 2, -.017), (W / n - .004, e - y - .003, .032), "Piso", 1, c=.004, hew=.0012, vary=.15, wear=-.25); y = e
    return p


def poste():
    p = Piece("PosteSala", seed=1); y = -IN - .045; p.label = "basa"; p.stone((0, y - .02, .17), (.38, .24, .34), "Piedra", c=.028, rough=.007); p.label = "poste"; p.box((0, y, (TOP + .32) / 2), (.25, .20, TOP - .32), "VigaOscura", 2, c=.020, hew=.005, seg=.35); return p


def esquina():
    p = Piece("EsquinaSala", 1); p.label = "basa"; p.stone((0, 0, .17), (.44, .44, .34), "Piedra", c=.028); p.label = "poste"; p.box((0, 0, (TOP + .32) / 2), (.29, .29, TOP - .32), "VigaOscura", 2, c=.022, hew=.005, seg=.35); return p


def techo(frames=COL_Y):
    p = Piece("TechoSala", 5); n = 16; slope = math.hypot(W/2, RIDGE - TOP); up = Vector((RIDGE - TOP, 0, W/2)).normalized(); p.label = "tabla"
    for s in (-1, 1):
        for i in range(n): x = s * W/2 * (i + .5) / n; p.sweep([(x, 0, roof(x) + .02), (x, L, roof(x) + .02)], (slope / n - .004, .03), "Tablazon", up=(s * up.x, 0, up.z), c=.003, hew=.001, vary=.16, seg=1.5)
        for i in range(11): y = .15 + i * (L - .3) / 10; p.beam((0, y, RIDGE - .07), (s * (W/2 - .02), y, TOP - .05), .11, .15, "VigaOscura", c=.012, hew=.004)
        if SALA > 1: p.label = "correa"; p.beam((s * COL_X, 0, roof(COL_X) - .20), (s * COL_X, L, roof(COL_X) - .20), .20, .22, "VigaOscura", c=.018, hew=.005)
    for s in (-1, 1): p.sweep([(s * W/4, 0, roof(W/4) + .06), (s * W/4, L, roof(W/4) + .06)], (slope, .02), "Tablazon", up=(s * up.x, 0, up.z), c=.001, seg=0)   # no light between the boards
    p.label = "cumbrera"; p.beam((0, 0, RIDGE - .16), (0, L, RIDGE - .16), .20, .26, "VigaOscura", c=.018, hew=.005)
    if SALA == 1:
        for y in COL_Y: p.label = "tirante"; p.beam((-W/2 + .05, y, TOP - .02), (W/2 - .05, y, TOP - .02), .22, .26, "VigaOscura", c=.018, hew=.006); p.beam((0, y, TOP + .10), (0, y, RIDGE - .26), .20, .20, "VigaOscura", up=(0, 1, 0), c=.016, hew=.005)
    for y in frames:   # principal rafters, and what stiffens them: struts from the king post's foot, or a collar over the arch
        for s in (-1, 1):
            p.label = "par"; p.beam((0, y, RIDGE - .17), (s * (W/2 - .04), y, roof(W/2 - .04) - .17), .20, .28, "VigaOscura", c=.018, hew=.005)
            if SALA == 1: p.label = "puntal"; p.beam((s * .06, y, TOP + .32), (s * 2.1, y, roof(2.1) - .28), .16, .18, "VigaOscura", c=.016, hew=.005)
        if SALA > 1: z = CROWN + .24; q = (RIDGE - .2 - z) / D.PITCH; p.label = "collar"; p.beam((-q, y, z), (q, y, z), .20, .22, "VigaOscura", c=.018, hew=.005); p.beam((0, y, z), (0, y, RIDGE - .26), .18, .18, "VigaOscura", up=(0, 1, 0), c=.016, hew=.005)
    p.label = "hastial"
    for y in (0,) + ((L,) if SALA == 1 else ()): p.push(at(0, y, TOP)); p.prism([(-W/2, 0), (W/2, 0), (0, RIDGE - TOP)], .40, "Revoque", c=.001, vary=0); p.pop()
    return p


VANOS = ((0, .75, 2.35, 4.90), (-1.95, .50, 2.35, 4.15), (1.95, .50, 2.35, 4.15))   # middle, half width, sill, spring of the three lancets


def ojiva(x, w, spring):
    """Top of a pointed arch of half width w, x from its middle."""
    return spring + math.sqrt(max(0, 4 * w * w - (abs(x) + w) ** 2))


def vitral(p, cx, w, sill, spring, colour):
    """Pointed window: stone surround, coloured panes in lead, the guild's shield in the middle one."""
    N = 14; arc = [(cx - w + 2 * w * i / (2 * N), ojiva(-w + 2 * w * i / (2 * N), w, spring)) for i in range(2 * N + 1)]; edge = [(cx - w, sill)] + arc + [(cx + w, sill)]
    p.label = "piedra"; p.sweep([(x + (x - cx) / w * .07, -.03, z + (.09 if abs(x - cx) < 1e-6 else 0)) for x, z in edge], (.17, .54), "Piedra", up=(0, 1, 0), c=.022, seg=0, tone=1.08); p.stone((cx, -.05, sill - .05), (2 * w + .46, .64, .16), "Piedra", c=.022, rough=.004, tone=1.08)
    p.label = "vidrio"; p.push(at(0, .02, 0)); p.prism([(x, z) for x, z in [(cx + w, sill)] + arc[::-1] + [(cx - w, sill)]][::-1], .008, "Vidrio", c=.0005, vary=0, wear=0); p.pop()
    inside = lambda x, z, m=0: abs(x - cx) < w - m and sill + m < z < ojiva(x - cx, w, spring) - m; step = w / (3 if w > .6 else 2); tall = step * 1.55; rows = int((ojiva(0, w, spring) - sill) / tall) + 2
    if colour:
        for r in range(rows * 2):
            for c in range(-6, 7):
                if (r + c) % 2: continue
                x, z = cx + c * step / 1.0, sill + r * tall / 1.0
                if not all(inside(*q) for q in ((x - step, z), (x + step, z), (x, z - tall), (x, z + tall))): continue
                if r % 4 == 3: continue   # the same on both sides
                p.push(at(x, .010, z)); k = .94; p.prism([(0, -tall * k), (step * k, 0), (0, tall * k), (-step * k, 0)], .006, ("VitralAzul", "VitralRojo", "VitralAzul", "VitralOro")[r % 4], c=.0005, vary=0, wear=0); p.pop()
        b = .13; path = [(cx - w + b / 2, sill + .02)] + [(cx + (x - cx) * (1 - b / 2 / w), z - b / 2) for x, z in arc] + [(cx + w - b / 2, sill + .02)]; p.sweep([(x, .008, z) for x, z in path], (b * .8, .006), "VitralAzul", up=(0, 1, 0), c=.0005, seg=0, vary=0)
        if w > .6: p.push(at(cx, -.012, sill + 2.42)); p.prism(crest(.98), .012, "Escudo", c=.002, fit=True); p.pop()
    p.label = "plomo"
    for sg in (-1, 1):
        for c in range(-14, 40):
            k = tall / step; f = lambda x: sg * k * (x - cx) + sill + c * tall; pts = [(x, f(x)) for x in (cx - w + 2 * w * i / 160 for i in range(161)) if inside(x, f(x))]
            if len(pts) > 6: p.sweep([(pts[0][0], .004, pts[0][1]), (pts[-1][0], .004, pts[-1][1])], (.010, .016), "Hierro", up=(0, 1, 0), c=.002, seg=0, caps=False)
    if w > .6:
        for z in (sill + .95 * 2.6,): p.box((cx, .004, z), (2 * w - .01, .05, .05), "Hierro", 0, c=.006)


def testero():
    """The end wall with its gable and the three lancets."""
    p = Piece("Testero", 6); e = W/2; p.label = "revoque"; xs = {-e, e, 0.0, -3.7, -2.9, 2.9, 3.7}
    for cx, w, *_ in VANOS: xs |= {round(cx - w + 2 * w * i / 16, 4) for i in range(17)}
    xs = sorted(xs)
    def slab(x0, x1, lo, hi):
        o = [(x0, lo(x0)), (x1, lo(x1)), (x1, hi(x1)), (x0, hi(x0))]; p.prism(o, .41, "Revoque", c=.0003, vary=0, wear=0)
    for x0, x1 in zip(xs, xs[1:]):
        m = (x0 + x1) / 2; v = next((q for q in VANOS if abs(m - q[0]) < q[1]), None)
        if v: cx, w, sill, spring = v; slab(x0, x1, lambda x: E.STONE_H, lambda x: sill); slab(x0, x1, lambda x: ojiva(max(-w, min(w, x - cx)), w, spring), roof)
        else: slab(x0, x1, lambda x: E.STONE_H, roof)
    p.label = "zocalo"; E.masonry(p, -e, e, 0, E.STONE_H - .06); p.box((0, .06, E.STONE_H / 2), (W, .36, E.STONE_H), "PiedraOscura", 0, c=.001, hew=0)
    for i in range(11): p.stone((-e + W * (i + .5) / 11, -IN - .015, E.STONE_H - .035), (W / 11 - .006, .15, .07), "Piedra", c=.014, rough=.005, tone=1.08)
    p.label = "entramado"; E.frame(p, (-e, E.STONE_H + .075), (e, E.STONE_H + .075), .15, .14)
    for s in (-1, 1):
        for x in (1.10, 2.78): E.frame(p, (s * x, E.STONE_H + .15), (s * x, roof(x) - .06), .20, .15, c=.018)
        E.frame(p, (s * 2.88, 3.1), (s * (e - .1), 3.1), .15, .14); E.curved(p, (s * (e - .16), 1.3), (s * 2.95, 3.02), s * .15, .13); E.curved(p, (s * (e - .16), 4.7), (s * 2.95, 3.2), -s * .13, .12)
        E.frame(p, (0 + s * .02, RIDGE - .20), (s * (e - .05), roof(e - .05) - .16), .22, .16, c=.018)
    for v in VANOS: vitral(p, *v, colour=SALA == 3)
    return p


def columna():
    """One side of an arch: column, the post over it, half the great arch and the tie to the wall. At x = 0; the hall's middle to -X... mirrored by turning."""
    stone = SALA == 3; p = Piece("ColumnaSala", 7); p.label = "basa"; p.stone((0, 0, .09), (.68, .68, .18), "Piedra", c=.03, rough=.006); p.stone((0, 0, .27), (.56, .56, .20), "Piedra", c=.04, rough=.006, tone=1.05); p.label = "fuste"
    if stone:
        p.lathe([(.265, .36), (.275, .40), (.262, .45), (.235, .49), (.228, 2.2), (.212, 3.84), (.226, 3.88), (.226, 3.93), (.205, 3.96), (.235, 4.06), (.29, 4.16)], "Piedra", n=28, tone=1.12); p.hoop((0, 0, .54), .232, .06, .012, "Laton", 32); p.hoop((0, 0, 3.74), .214, .06, .012, "Laton", 32)
        p.stone((0, 0, 4.23), (.66, .66, .15), "Piedra", c=.03, rough=.005, tone=1.08)
    else: p.box((0, 0, 2.3), (.36, .36, 3.88), "VigaOscura", 2, c=.045, hew=.006, seg=.4); p.box((0, 0, .47), (.42, .42, .06), "Hierro", 0, c=.008, hew=0); p.box((0, 0, 4.23), (.52, .52, .15), "RobleOscuro", 0, c=.024)
    p.label = "arco"; top = roof(COL_X) - .31; p.box((0, 0, (SPRING - .06 + top) / 2 + .01), (.24, .24, top - SPRING + .10), "VigaOscura", 2, c=.022, hew=.005)
    N = 14; R = CROWN - SPRING; p.sweep([(-COL_X + (COL_X - .02) * math.cos(i / N * math.pi / 2) if i < N else -COL_X, 0, SPRING + .02 + R * math.sin(i / N * math.pi / 2)) for i in range(N + 1)], (.22, .24), "VigaOscura", up=(0, 1, 0), c=.022, hew=.005, seg=.3)
    p.beam((0, 0, 4.42), (W/2 - COL_X - .14, 0, 4.42), .20, .22, "VigaOscura", c=.018, hew=.005)
    if stone:
        p.push(at(-COL_X, -.135, CROWN - .02)); p.prism(crest(.46), .05, "Escudo", c=.008, fit=True); p.pop()
    return p


def tarima():
    p = Piece("Tarima", 8); p.label = "grada"; y1 = L - IN - .175
    for k in range(STEPS):
        y0 = DAIS_Y + k * .34; d = 1.0; x1 = DAIS_X - .0 * k; n = 6; z = RISE * (k + .5)
        if k == STEPS - 1: m = 4
        else: m = 1; y1_ = y0 + .42
        ye = y1 if k == STEPS - 1 else y0 + .42
        for i in range(n):
            for j in range(m): p.stone((-x1 + 2 * x1 * (i + .5) / n, y0 + (ye - y0) * (j + .5) / m, z), (2 * x1 / n - .004, (ye - y0) / m - .004, RISE - .001), "Piedra", c=.012, rough=.0008, tone=1.12 if SALA == 3 else 1.0)
        if k and k < STEPS: p.box((0, (y0 + y1) / 2 + .02, RISE * k / 2), (2 * x1 - .03, y1 - y0 - .04, RISE * k - .004), "PiedraOscura", 0, c=.002, hew=0)
        if SALA == 3: p.box((0, y0 - .003, RISE * (k + 1) - .035), (2 * x1 - .06, .012, .022), "Laton", 0, c=.003, hew=0)
    return p


def alfombra():
    """The runner, from the door up the steps to the desk."""
    p = Piece("AlfombraSala", 9); p.label = "alfombra"; path = [(1.0, 0)]
    for k in range(STEPS): y = DAIS_Y + k * .34; path += [(y, RISE * k), (y, RISE * (k + 1))]
    path += [(DESK_Y - .60, UP)]; fine = [path[0]]
    for a, b in zip(path, path[1:]): n = max(2, round(math.dist(a, b) / .20)); fine += [(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(1, n + 1)]
    s = [0.0]
    for a, b in zip(fine, fine[1:]): s.append(s[-1] + math.dist(a, b))
    n = len(fine) - 1; w = 1.9; p.sheet(lambda u, v: ((u - .5) * w, fine[round(v * n)][0] - .024, fine[round(v * n)][1] + .0052), 6, n, "Alfombra", thick=.010, uv=(0, 0, 1, 1), vary=0); return p


def dosel():
    """Carved back of the governor's seat, 2.9 m high: it stands behind the armchair."""
    p = Piece("DoselTrono", 10); w, spring, N = .60, 1.95, 12; out = lambda q, up=0: [(-q, .30)] + [(-q + 2 * q * i / (2 * N), ojiva(-q + 2 * q * i / (2 * N), q, spring) * 1.0 - up) for i in range(2 * N + 1)] + [(q, .30)]
    p.label = "mueble"; p.box((0, 0, .15), (1.56, .34, .30), "RobleOscuro", 0, c=.016, hew=.002); p.box((0, -.02, .32), (1.62, .38, .05), "Roble", 0, c=.012)
    p.prism(out(w)[::-1], .09, "RobleOscuro", c=.012); p.push(at(0, -.052, 0)); p.prism(out(w - .10, .02)[::-1], .028, "CueroAzul", c=.010, tone=(.7, 1.0, 1.9)); p.pop()
    p.label = "ribete"; p.sweep([(x, -.056, z) for x, z in out(w - .05, .01)], (.035, .035), "Laton", up=(0, 1, 0), c=.008, seg=0)
    for s in (-1, 1):
        p.label = "pilar"; p.box((s * .69, 0, 1.36), (.15, .17, 2.06), "RobleOscuro", 2, c=.016, hew=.002); p.box((s * .69, 0, 2.42), (.20, .22, .07), "Roble", 0, c=.012); p.box((s * .69, -.088, 1.36), (.07, .014, 1.7), "Roble", 2, c=.006)
        p.lathe([(.05, 0), (.066, .02), (.04, .05), (.062, .09), (.072, .13), (.055, .18), (.022, .21), (.03, .23), (.012, .28), (.003, .30)], "Laton", n=18, m=at(s * .69, 0, 2.45))
        for z in (.50, 2.22): p.box((s * .69, 0, z), (.165, .185, .035), "Laton", 0, c=.005, hew=0)
    p.label = "escudo"; p.push(at(0, -.082, 2.06)); p.prism(crest(.50), .05, "Escudo", c=.009, fit=True); p.pop()
    for k in range(-3, 4): a = math.radians(k * 17); p.push(at(.0, -.066, 2.06) @ rot("Y", math.degrees(a))); p.prism([(-.018, .30), (.018, .30), (0, .455 if k % 2 == 0 else .40)], .014, "Laton", c=.003); p.pop()
    return p


def estandarte():
    """A column's banner on its two iron arms."""
    p = M.estandarte(1, .62, 1.75); p.label = "brazo"
    for s in (-1, 1): p.box((s * .08, .045, 0), (.022, .13, .022), "Hierro", 1, c=.004, hew=0)
    return p


def sala():
    S.put("Edificio", "PisoSala", piso); S.put("Techo", "TechoSala", techo)
    put = lambda k, w, v, x, y, t: S.put("Edificio", f"Muro_{k}_{w}m_{v}", lambda: E.wall(w, k, 1 + v), x, y, 0, t)
    for x, w, k in ((-3.75, 1.5, "liso"), (-2.25, 1.5, "liso"), (0, 3, "porton"), (2.25, 1.5, "liso"), (3.75, 1.5, "liso")): put(k, w, 0, x, 0, 180)
    if SALA == 1:
        for x, w, k in ((-3.75, 1.5, "liso"), (-1.5, 3, "ventana"), (1.5, 3, "ventana"), (3.75, 1.5, "liso")): put(k, w, 1, x, L, 0)
        for x in (-3, 0, 3): S.put("Edificio", "PosteSala", poste, x, L)
    else: S.put("Edificio", "Testero", testero, 0, L)
    for s in (-1, 1):
        for i, k in enumerate(("liso", "ventana", "ventana", "liso") if s > 0 else ("liso",) * 4): put(k, 3, i % 2,   # the other side is shared with the class room
            s * W/2, 1.5 + 3 * i, -90 * s)
        for y in COL_Y: S.put("Edificio", "PosteSala", poste, s * W/2, y, 0, -90 * s)
        for y in (IN + .08, L - IN - .08): S.put("Edificio", "EsquinaSala", esquina, s * (W/2 - IN - .08), y)
        S.put("Edificio", "PosteSala", poste, s * 1.62, 0, 0, 180)
        if SALA > 1:
            for y in COL_Y: S.put("Techo", "ColumnaSala", columna, s * COL_X, y, 0, 0 if s > 0 else 180)
    if STEPS: S.put("Edificio", "Tarima", tarima)
    lamp = lambda x, y, t: S.put("Muebles", "FarolPared", M.farol_pared, x, y, 0, t)
    for s in (-1, 1): lamp(s * 1.62, IN + D.POST, 180); lamp(s * (W/2 - IN - D.POST), 9, -90 * s); (lamp(s * (W/2 - IN - D.POST), 3, -90 * s) if SALA > 1 else None)


def muebles():
    z = UP; S.put("Muebles", "EscritorioJefe", M.escritorio, 0, DESK_Y, z); S.put("Muebles", "SillonJefe", M.silla_jefe, 0, CHAIR_Y, z)
    seats = {1: (-.62, .62), 2: (-1.45, 1.45), 3: (-2.35, -1.45, 1.45, 2.35)}[SALA]
    for x in seats: S.put("Muebles", "Silla", M.silla, x, DESK_Y - 1.5 if SALA == 1 else 7.1 + .12 * abs(x), 0, 180 + math.copysign({.62: 6, 1.45: 20, 2.35: 34}[abs(x)], x))
    if SALA == 1: S.put("Muebles", "Estanteria", M.estanteria, -W/2 + IN + D.COPING + .19, 10.4, 0, 90); return
    S.put("Muebles", "AlfombraSala", alfombra)
    for s in (-1, 1): S.put("Muebles", "Estanteria", M.estanteria, s * (W/2 - IN - D.COPING - .19), 1.55, 0, -90 * s)
    S.put("Muebles", "MapaRegion", M.mapa, W/2 - IN - D.TIMBER, 10.5, 0, -90)
    for y, low in ((4.5, 3.75), (7.5, 5.0))[:SALA - 1]: S.put("Muebles", f"LamparaRueda_{low}", lambda: M.lampara(1, RIDGE - .29 - low), 0, y, RIDGE - .29)   # high enough to leave the window clear from the door
    for s in (-1, 1):
        for y in COL_Y if SALA == 3 else (9,): S.put("Muebles", "EstandarteAlto", estandarte, s * COL_X, y - .28, 3.62)
    if SALA < 3: return
    S.put("Muebles", "DoselTrono", dosel, 0, CHAIR_Y + .66, z)
    for s in (-1, 1): S.put("Muebles", "Perchero", A.perchero, s * 2.15, 9.75, z); A.maniqui("placas", s * 2.15, 9.75, 0, z=z)
    S.put("Muebles", "Estanteria", M.estanteria, -W/2 + IN + D.COPING + .19, 10.4, 0, 90)


VIEWS = {"sala": ((0, .62, 1.72), (0, 10.5, 2.55), 66), "sala_trono": ((-1.75, 5.7, 1.62), (.25, 10.4, 1.95), 56), "sala_desde_trono": ((1.35, 10.75, 2.25), (-.75, 2.0, 1.35), 64)}


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; opt = dict(q.split("=") for q in a if "=" in q)
    if "ver" not in a:
        bpy.ops.wm.read_factory_settings(use_empty=True); sala(); muebles(); S.lamps(); obs = [o for o in bpy.data.objects if o.type == "MESH" and "piezas" in o]; tris = lambda o: sum(len(q.vertices) - 2 for q in o.data.polygons); print("TRIS", sum(map(tris, obs)), {k: tris(o) for k, o in S.MESH.items()})
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(S.OUT, f"sala{SALA}.blend"), compress=False)
    else:
        luz.engine(int(opt.get("s", 64))); luz.world(2.6); s = bpy.context.scene; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"; s.view_settings.exposure = float(opt.get("ev", 0)); fill = float(opt.get("fill", 420))
        luz.area((0, 5, TOP - .3), (0, 5, 0), 5.0, fill, (1, .93, .82)); luz.area((0, 5, .06), (0, 5, 3), 7.0, fill * .35, (1, .88, .74)); q = Piece("Afuera"); q.box((0, -.7, 1.7), (4, .1, 3.6), "VigaOscura", 0); q.finish()
        if SALA > 1: luz.area((0, L + 1.4, 5.2), (0, 5, .4), 3.2, 900, (1, .94, .82))
        if "gente" in a:
            import figuras, armaduras; old = set(bpy.data.objects); figuras.people([("jefe", -1.62, DESK_Y + .1, 8)])
            for o in set(bpy.data.objects) - old:
                if not o.parent: o.matrix_world.translation.z += UP
            if SALA == 3: armaduras.guest("cuero", .05, 5.6, 180)
        for n in [q for q in a if q in VIEWS] or list(VIEWS): luz.camera(*VIEWS[n]); luz.render(os.path.join(opt.get("dir", os.path.join(piezas.ROOT, "docs", "galeria", "gremio_nuevo")), n + ".jpg"), int(opt.get("px", 1920)), int(opt.get("px", 1920)) * 9 // 16)
