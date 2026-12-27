"""The class room: where whoever reincarnates appears and learns their class. Same size and shell as the governor's hall (sala.py).
ESTILO=A blender -b --factory-startup --python clase.py       -> salida/clase.blend
blender -b salida/clase.blend --python clase.py -- ver [view ...] [gente] [px=] [s=] [dir=]
Origin: middle of the door wall (the reception's side), +Y towards the crystal. In the game +Y is east: -X is the outside wall, +X the one shared with the governor's hall."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector, Matrix
import sala as H, distribucion as D, piezas, edificio as E, muebles as M, escena as S, luz
from piezas import Piece, at, rot
W, L, IN = H.W, H.L, H.IN; COL_Y = (1.5, 4.5, 7.5, 10.5); CIRC, CR, CH = 6.0, 2.4, .10; CRY = 10.15
CLASES = ("Guerrero", "Caballero", "Luchador", "Ladron", "Tirador", "Hechicero", "Brujo", "Sanador")
pol = lambda r, a: (r * math.cos(a), r * math.sin(a))
ngon = lambda r, n, a0=0: [pol(r, a0 + 2 * math.pi * i / n) for i in range(n)]


def flat(p, outline, z, h, mat, **k):
    """An outline in plan, `h` tall from z."""
    p.push(at(0, 0, z + h / 2) @ rot("X", -90)); p.prism(outline, h, mat, **k); p.pop()


def gem(p, m, r, h, mat): p.lathe([(.002, 0), (r * .80, h * .30), (r, h * .42), (r * .86, h * .66), (.002, h)], mat, n=6, m=m, vary=0)


def circulo():
    """Summoning circle: a low stone dais inlaid with brass and light, four lit pylons at its corners."""
    p = Piece("CirculoInvocacion", 3); r = p.rng; p.label = "piedra"
    for r0, r1, n, mat, tone in ((1.80, CR, 24, "Piedra", 1.1), (1.06, 1.80, 16, "PiedraOscura", 1.0), (0, 1.06, 8, "Piedra", 1.15)):
        for i in range(n):
            g = .003; a0, a1 = 2 * math.pi * i / n, 2 * math.pi * (i + 1) / n; k = 5; arc = [a0 + (a1 - a0) * j / k for j in range(k + 1)]; out = [pol(r1 - g, a) for a in arc]; flat(p, out + ([pol(r0 + g, a) for a in arc[::-1]] if r0 else [(0, 0)]), 0, CH, mat, c=.006, tone=tone, vary=.06)
    p.label = "laton"
    for q in (1.80, 1.06, 2.30): p.hoop((0, 0, CH + .001), q - .016, .012, .032, "Laton", 96)
    p.label = "luz"
    for q in (1.70, 1.17): p.hoop((0, 0, CH + .001), q - .012, .010, .024, "Magia", 96)
    for i in range(8): a, b = (Vector((*pol(1.68, math.pi / 8 + k * math.pi / 4), CH + .001 + .0008 * (i % 4))) for k in (i, i + 3)); p.sweep([a, b], (.026, .010), "Magia", c=.001, seg=0, vary=0)
    for i in range(24):   # runes on the outer ring
        a = 2 * math.pi * (i + .5) / 24; p.push(at(*pol(2.05, a), CH + .002) @ rot("Z", math.degrees(a) - 90)); p.box((0, 0, 0), (.018, .19, .008), "Magia", 1, c=.001, hew=0, vary=0)
        for _ in range(2): s = r.choice((-1, 1)); y = r.uniform(-.06, .07); p.sweep([(0, y, 0), (s * .065, y + r.choice((-.045, 0, .045)), 0)], (.018, .008), "Magia", c=.001, seg=0, vary=0)
        p.pop()
    for i in range(4):
        x, y = pol(2.86, math.pi / 4 + i * math.pi / 2); p.label = f"pilon{i}"; m = at(x, y, 0)
        p.push(m); flat(p, ngon(.25, 8, math.pi / 8), 0, .10, "Piedra", c=.014); flat(p, ngon(.19, 8, math.pi / 8), .10, .08, "Piedra", c=.012, tone=1.08); flat(p, ngon(.115, 8, math.pi / 8), .17, .60, "Piedra", c=.012, tone=1.12); flat(p, ngon(.18, 8, math.pi / 8), .77, .08, "Piedra", c=.014, tone=1.08)
        p.hoop((0, 0, .70), .104, .04, .012, "Laton", 32); p.hoop((0, 0, .86), .085, .025, .02, "Laton", 32); p.pop(); gem(p, at(x, y, .85), .075, .36, "Cristal")
    return p


def cristal():
    """The vocation crystal on its stepped pedestal, with a gem for each class around it."""
    p = Piece("CristalVocacion", 4); a0 = math.pi / 8; p.label = "grada"
    for k, q in enumerate((1.45, 1.08)):
        for i in range(8):
            a, b = a0 + i * math.pi / 4, a0 + (i + 1) * math.pi / 4; flat(p, [(0, 0), pol(q, a + .002), pol(q, b - .002)], .15 * k, .15, "Piedra", c=.008, tone=1.05 + .08 * k, vary=.06)
        for i in range(8): p.beam((*pol(q - .06, a0 + i * math.pi / 4), .15 * (k + 1)), (*pol(q - .06, a0 + (i + 1) * math.pi / 4), .15 * (k + 1)), .022, .008, "Laton", c=.001, hew=0)
    p.label = "pedestal"
    for q, z, h, t in ((.42, .30, .12, 1.0), (.34, .42, .09, 1.1), (.21, .51, .50, 1.15), (.30, .98, .07, 1.1), (.40, 1.05, .10, 1.05)): flat(p, ngon(q, 8, a0), z, h, "Piedra", c=.016, tone=t)
    p.hoop((0, 0, .56), .200, .05, .025, "Laton", 40); p.hoop((0, 0, .95), .200, .05, .025, "Laton", 40); p.hoop((0, 0, 1.155), .155, .03, .035, "Laton", 40)
    for i in range(4):   # claws that hold it
        a = i * math.pi / 2 + math.pi / 4; p.sweep([(*pol(q, a), z) for q, z in ((.175, 1.15), (.235, 1.24), (.225, 1.36), (.165, 1.46))], (.030, .022), "Laton", up=(*pol(1, a + math.pi / 2), 0), c=.006, seg=0)
    p.label = "cristal"; gem(p, at(0, 0, 1.14), .195, 1.12, "Cristal")
    for i, (x, y, tilt, r, h) in enumerate(((.13, .05, 24, .07, .46), (-.12, .07, -26, .065, .40), (.03, -.13, 0, .06, .34))): gem(p, at(x, y, 1.15) @ rot("Y", tilt) @ rot("X", 20 if i == 2 else 0), r, h, "Cristal")
    for i in range(8): a = math.pi / 8 + i * math.pi / 4 - math.pi / 2; p.label = f"gema{i}"; x, y = pol(.33, a); p.hoop((x, y, 1.155), .028, .02, .012, "Laton", 20); gem(p, at(x, y, 1.145), .034, .13, f"Esmalte{i}")
    return p


def simbolo(p, i):
    """What each class carries, in brass, within a circle of .27 m."""
    B = "Laton"; pr = lambda o, d=.030, m=B: p.prism(o, d, m, c=.004, vary=.03); mir = lambda o: [(-x, z) for x, z in o]
    def blade(l, w, g):
        pr([(-w, -.02), (w, -.02), (w * .8, l * .78), (0, l), (-w * .8, l * .78)]); pr([(-g, -.05), (g, -.05), (g, -.02), (-g, -.02)], .042); pr([(-.014, -.17), (.014, -.17), (.014, -.05), (-.014, -.05)])
        p.push(at(0, 0, -.185)); pr(ngon(.026, 14), .040); p.pop()
    if i == 0: p.push(at(0, 0, -.035)); blade(.29, .032, .10); p.pop()
    elif i == 1:
        o = [(a * .36 - .18, .20 - b * .42) for a, b in H.TF.shield()]; pr(o, .024); p.push(at(0, -.016, .0)); p.prism([(x * .80, z * .80) for x, z in o], .016, "Esmalte1", c=.003, vary=0); p.pop(); p.push(at(0, -.026, 0)); pr([(-.018, -.13), (.018, -.13), (.018, .13), (-.018, .13)], .016); pr([(-.10, .035), (.10, .035), (.10, .07), (-.10, .07)], .014); p.pop()
    elif i == 2:   # a closed gauntlet, knuckles up
        for k, (top, w) in enumerate(((.150, .066), (.168, .068), (.162, .066), (.138, .060))): x = -.100 + .066 * k; pr([(x - w/2, -.05), (x + w/2, -.05), (x + w/2, top - .030), (x + w/2 - .012, top - .008), (x, top), (x - w/2 + .012, top - .008), (x - w/2, top - .030)], .048)
        p.push(at(0, -.030, 0)); pr([(-.150, -.050), (-.095, -.075), (.060, -.020), (.082, .010), (.070, .040), (.035, .046), (-.090, .012), (-.150, .030)], .036); p.pop()
        pr([(-.133, -.115), (.128, -.115), (.131, -.040), (-.133, -.040)], .040); pr([(-.085, -.225), (.080, -.225), (.105, -.110), (-.110, -.110)], .034); p.push(at(0, -.006, 0)); pr([(-.112, -.142), (.108, -.142), (.112, -.112), (-.116, -.112)], .046); p.pop()
    elif i == 3:
        for s in (-1, 1): p.push(at(0, -.010 * s, .0) @ rot("Y", 38 * s) @ at(0, 0, -.045)); blade(.27, .024, .065); p.pop()
    elif i == 4:
        p.sweep([(-.075 + .175 * math.cos(a), 0, .235 * math.sin(a)) for a in [math.radians(-82 + 164 * k / 14) for k in range(15)]], (.026, .026), B, up=(0, 1, 0), c=.005, seg=0); p.sweep([(-.050, 0, -.232), (-.050, 0, .232)], (.008, .008), B, up=(0, 1, 0), c=.001, seg=0)
        p.push(at(0, -.012, 0)); pr([(-.21, -.008), (.17, -.008), (.17, .008), (-.21, .008)], .018); pr([(.15, -.038), (.235, 0), (.15, .038)], .022)
        for s in (-1, 1): pr([(-.225, s * .035), (-.16, s * .006), (-.12, s * .006), (-.18, s * .035)], .014)
        p.pop()
    elif i == 5:
        pr([pol(.24 if k % 4 == 0 else .15 if k % 4 == 2 else .062, math.pi / 2 + k * math.pi / 8) for k in range(16)], .026); p.push(at(0, -.018, 0)); p.prism(ngon(.045, 20), .020, "Esmalte5", c=.004, vary=0); p.pop()
    elif i == 6:
        a = [math.radians(50 + 260 * k / 28) for k in range(29)]; c = [math.radians(303 - 246 * k / 24) for k in range(25)]; pr([pol(.235, q) for q in a] + [(.085 + .185 * math.cos(q), .185 * math.sin(q)) for q in c][1:-1], .028)
        pr([(.075, -.115), (.115, -.075), (.118, -.02), (.095, .03), (.10, .10), (.055, .055), (.022, -.005), (.018, -.06), (.040, -.10)], .026)
    else:
        q, w = .215, .052; pr([(-w, -q), (w, -q), (w, -w), (q, -w), (q, w), (w, w), (w, q), (-w, q), (-w, w), (-q, w), (-q, -w), (-w, -w)], .028)
        for k in range(4): p.push(rot("Y", 45 + 90 * k)); pr([(-.016, .10), (.016, .10), (0, .215)], .020); p.pop()


def emblema(i):
    """A class's medallion, strapped to a column: in the game the one of the class just revealed can light up."""
    p = Piece("Emblema" + CLASES[i], 20 + i); side = 1 if i % 2 else -1; p.hoop((0, 0, 0), .205, .10, .030, "Hierro", 32)
    for turn in (-30 * side, 180 + 30 * side):   # one face for who comes in, one for who has just been summoned
        p.push(rot("Z", turn)); p.label = "disco"; p.push(at(0, -.285, 0)); p.prism(ngon(.36, 48), .10, "Piedra", c=.016, tone=1.1); p.pop(); p.push(at(0, -.340, 0)); p.prism(ngon(.285, 48), .018, f"Esmalte{i}", c=.002, vary=0); p.pop()
        p.hoop((0, 0, 0), .276, .034, .030, "Laton", 48, m=at(0, -.342, 0) @ rot("X", 90))
        for k in range(8): p.lathe([(.017, 0), (.014, .008), (.004, .012)], "Laton", n=12, m=at(.335 * math.cos(k * math.pi / 4 + .39), -.334, .335 * math.sin(k * math.pi / 4 + .39)) @ rot("X", 90))
        p.label = "simbolo"; p.push(at(0, -.360, 0) @ Matrix.Diagonal((.90, 1, .90, 1))); simbolo(p, i); p.pop(); p.pop()
    return p


def astrolabio():
    """Three brass rings around a crystal, over the circle. Pivot at the top of its rod."""
    p = Piece("Astrolabio", 12); z = 5.48 - H.RIDGE; p.label = "vara"; p.lathe([(.07, -.03), (.07, 0)], "Hierro", n=20); p.sweep([(0, 0, 0), (0, 0, z + .955)], (.028, .028), "Hierro", up=(0, 1, 0), c=.005, seg=0); p.lathe([(.02, 0), (.05, .03), (.02, .08)], "Laton", n=20, m=at(0, 0, z + .95))
    for q, a, b, w in ((.94, 90, 0, .06), (.86, 68, 62, .05), (.78, 24, -40, .045)):
        p.hoop((0, 0, 0), q, w, .022, "Laton", 72, m=at(0, 0, z) @ rot("Z", b) @ rot("X", a))
    p.sweep([(0, 0, z + .95), (0, 0, z + .24)], (.012, .012), "Laton", up=(0, 1, 0), c=.002, seg=0); gem(p, at(0, 0, z - .26), .13, .52, "Cristal")
    for k in range(8): a = k * math.pi / 4; x, y = pol(.955, a); gem(p, at(x, 0, z + y - .05), .022, .10, f"Esmalte{k}")
    return p


def mensula():
    p = Piece("MensulaClase", 2); p.label = "piedra"; y = -IN; p.stone((0, y - .10, 4.20), (.32, .34, .22), "Piedra", c=.024, rough=.004, tone=1.08); p.stone((0, y - .05, 4.01), (.24, .22, .18), "Piedra", c=.03, rough=.004); return p


def clase():
    S.put("Edificio", "PisoSala", H.piso); S.put("Techo", "TechoSala", lambda: H.techo(COL_Y)); put = lambda k, w, v, x, y, t: S.put("Edificio", f"Muro_{k}_{w}m_{v}", lambda: E.wall(w, k, 1 + v), x, y, 0, t)
    for x, w, k in ((-3.75, 1.5, "liso"), (-2.25, 1.5, "liso"), (0, 3, "porton"), (2.25, 1.5, "liso"), (3.75, 1.5, "liso")): put(k, w, 0, x, 0, 180)
    S.put("Edificio", "Testero", H.testero, 0, L)
    for s in (-1, 1):
        for i in range(4): put("ventana" if s < 0 else "liso", 3, i % 2, s * W/2, 1.5 + 3 * i, -90 * s)
        for y in (3, 6, 9): S.put("Edificio", "PosteSala", H.poste, s * W/2, y, 0, -90 * s)
        for y in (IN + .08, L - IN - .08): S.put("Edificio", "EsquinaSala", H.esquina, s * (W/2 - IN - .08), y)
        S.put("Edificio", "PosteSala", H.poste, s * 1.62, 0, 0, 180); S.put("Muebles", "FarolPared", M.farol_pared, s * 1.62, IN + D.POST, 0, 180)
        for y in (3, 9): S.put("Muebles", "FarolPared", M.farol_pared, s * (W/2 - IN - D.POST), y, 0, -90 * s)
        for i, y in enumerate(COL_Y):
            S.put("Techo", "ColumnaSala", H.columna, s * H.COL_X, y, 0, 0 if s > 0 else 180); S.put("Edificio", "MensulaClase", mensula, s * W/2, y, 0, -90 * s)
            k = 2 * i + (s > 0); S.put("Muebles", "Emblema" + CLASES[k], lambda k=k: emblema(k), s * H.COL_X, y, 2.95)
    S.put("Muebles", "CirculoInvocacion", circulo, 0, CIRC); S.put("Muebles", "CristalVocacion", cristal, 0, CRY); S.put("Techo", "Astrolabio", astrolabio, 0, CIRC, H.RIDGE - .29)
    for (x, y, z), w, r in (((0, CIRC, .55), 38, .5), ((0, CRY - .55, 1.75), 75, .25), ((0, CIRC, 5.0), 45, .2)):
        l = bpy.data.lights.new("Magia", "POINT"); l.energy = w; l.color = (.25, .68, 1); l.shadow_soft_size = r; q = bpy.data.objects.new("Magia", l); q.location = (x, y, z); S.col("Luces").objects.link(q)


VIEWS = {"clase": ((0, .62, 1.72), (0, 10.5, 2.75), 68), "clase_circulo": ((0, 6.5, 1.75), (0, 10.3, 1.95), 62), "clase_desde_cristal": ((-1.5, 10.9, 2.15), (.55, 3.2, 1.5), 66)}


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; opt = dict(q.split("=") for q in a if "=" in q)
    if "ver" not in a:
        bpy.ops.wm.read_factory_settings(use_empty=True); clase(); S.lamps(); t = lambda o: sum(len(q.vertices) - 2 for q in o.data.polygons); obs = [o for o in bpy.data.objects if o.type == "MESH"]; print("TRIS", sum(map(t, obs)), {k: t(o) for k, o in S.MESH.items()}); bpy.ops.wm.save_as_mainfile(filepath=os.path.join(S.OUT, "clase.blend"), compress=False)
    else:
        luz.engine(int(opt.get("s", 64))); luz.world(2.5); s = bpy.context.scene; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"
        luz.area((0, 5, H.TOP - .3), (0, 5, 0), 5.0, 430, (1, .91, .76)); luz.area((0, 5, .16), (0, 5, 3), 7.0, 150, (1, .88, .74)); luz.area((0, L + 1.4, 5.2), (0, 5, .4), 3.2, 800, (1, .94, .82)); q = Piece("Afuera"); q.box((0, -.7, 1.7), (4, .1, 3.6), "VigaOscura", 0); q.finish()
        if "gente" in a:
            import figuras, armaduras; figuras.people([("recepcionista", 1.95, 8.95, -60)]); armaduras.guest("tela", 0, 5.7, 180); next(o for o in bpy.data.objects if o.name.startswith("Lugar_tela")).location.z += CH
        for n in [q for q in a if q in VIEWS] or list(VIEWS): luz.camera(*VIEWS[n]); luz.render(os.path.join(opt.get("dir", os.path.join(piezas.ROOT, "docs", "galeria", "gremio_nuevo")), n + ".jpg"), int(opt.get("px", 1920)), int(opt.get("px", 1920)) * 9 // 16)
