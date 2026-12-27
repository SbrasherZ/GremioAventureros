"""The guild's storeroom with shelves, weapon racks and armour stands, in three sizes: 7 x 5 (the game's), 9 x 7 and 9 x 10 m. The door and the wall on its right never move.
ALMACEN=1|2|3 MODO=vacio|lleno SURTIDO=0..1 ESTILO=A blender -b --factory-startup --python almacen.py          -> salida/almacen_<MODO>.blend
blender -b salida/almacen_lleno.blend --python almacen.py -- ver [view ...] [px=] [s=] [dir=] [gente]
Origin: middle of the door's wall line; the room goes to +Y. A piece's front is its -Y, its back goes to the wall."""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, bmesh
from mathutils import Vector, Matrix
import distribucion as D; ALM = int(os.environ.get("ALMACEN", "1")); D.WALL_TOP, D.RIDGE = 3.2, 3.2 + 2.5 * D.PITCH   # before the building's modules are read
import piezas, edificio as E, muebles as M, escena as S, luz
from piezas import Piece, at, rot
X0, X1, L, IN = -3.5 if ALM == 1 else -5.5, 3.5, {1: 5.0, 2: 7.0, 3: 10.0}[ALM], D.THICK / 2; W = X1 - X0; KEY = "" if ALM == 1 else str(ALM)
BEAMS = (-1.5, 1.5) if ALM == 1 else (-1.9, 1.2)
SHELF_L, SHELF_D, SHELF_Z = 2.0, .50, (.14, .66, 1.18, 1.70)
NOMBRES = {"pocion": "POCIONES", "trigo": "TRIGO", "madera": "MADERA", "tela": "TELA", "bolsa": "SEMILLAS", "antorcha": "ANTORCHAS", "hierro": "HIERRO", "cuero": "CUERO", "agua": "MANÁ", "piedra": "PIEDRA", "remedio": "ANTÍDOTOS", "laton": "COBRE"}
ARMAS = ("espada", "espada", "hacha", "espada", "lanza", "maza", "baston", "espada", "arco", "lanza")


def estante(seed=1, full=1.0, first=0):
    """Store shelves: four boards, three products each with its name on a plate; `full` 0 to 1 is the stock."""
    p = Piece("EstanteAlmacen", seed); h = 2.16; p.label = "mueble"
    for sx in (-1, 1):
        for sy in (-1, 1): p.box((sx * (SHELF_L/2 - .04), sy * (SHELF_D/2 - .04), h/2), (.08, .08, h), "VigaOscura", 2, c=.011, hew=.002)
        for z in (.30, 1.30): p.beam((sx * (SHELF_L/2 - .04), -SHELF_D/2 + .05, z), (sx * (SHELF_L/2 - .04), SHELF_D/2 - .05, z + .62), .05, .035, "RobleOscuro", up=(1, 0, 0), c=.006, hew=.001)
    for z in SHELF_Z + (h - .03,):
        for k in range(3): p.box((0, -SHELF_D/2 + SHELF_D * (k + .5) / 3, z - .0175), (SHELF_L - .004 if z > h - .1 else SHELF_L - .165, SHELF_D / 3 - .004, .035), "Roble", 0, c=.005, hew=.001, vary=.14)
        if z < h - .1: p.box((0, -SHELF_D/2 + .012, z - .055), (SHELF_L - .15, .03, .085), "RobleOscuro", 0, c=.006, hew=.001); p.box((0, SHELF_D/2 - .012, z - .055), (SHELF_L - .15, .03, .06), "RobleOscuro", 0, c=.006)
    for sx in (-1, 1): p.box((sx * (SHELF_L/2 - .04), 0, h - .095), (.05, SHELF_D - .06, .07), "RobleOscuro", 1, c=.008)
    for i in range(12):
        kind = M.GENEROS[(i + first) % 12]; x, z = (i % 3 - 1) * .60, SHELF_Z[3 - i // 3]; p.label = "placa"
        p.box((x, -SHELF_D/2 - .005, z - .055), (.34, .012, .062), "RobleClaro", 0, c=.004, hew=0); p.text(NOMBRES[kind], .036, .003, "Hierro", at(x, -SHELF_D/2 - .0105, z - .055))
        for y in (.10, -.11): p.push(at(x, y, z - .001) @ Matrix.Scale(1.45, 4)); M.surtido(p, kind, 0, 0, 0, full); p.pop()
    return p


def arma(p, kind, X, i):
    p.label = kind; y = -.115
    if kind == "espada": M.espada(p, at(X, y, 1.038), (.80, .84, .76, .88)[i % 4], jewel=("CueroRojo", "CueroAzul", "Cuero", "CueroVerde")[i % 4]); return
    pole = lambda h, r=.030, m="RobleClaro": p.sweep([(X, -.105, .225), (X, -.075, h)], (r, r), m, up=(0, 1, 0), n=10, seg=.3, hew=.001)
    if kind == "hacha": pole(1.42); p.push(at(X, -.078, 1.30)); p.prism([(-.05, -.04), (.05, -.05), (.12, -.12), (.150, 0), (.12, .12), (.05, .05), (-.05, .04), (-.09, 0)], .022, "Acero", c=.009, wear=.15); p.pop()
    elif kind == "lanza": pole(1.95, .028); p.sweep([(X, -.076, 1.93), (X, -.074, 2.02), (X, -.070, 2.22)], [(.03, .022), (.062, .014), (.004, .004)], "Acero", up=(0, 1, 0), c=.004, seg=0)
    elif kind == "maza":
        pole(1.24, .032); p.lathe([(.022, 0), (.05, .02), (.062, .065), (.05, .11), (.02, .135), (.004, .14)], "Acero", n=12, m=at(X, -.078, 1.20))
        for k in range(6): a = k * math.pi / 3; p.push(at(X, -.078, 1.265) @ rot("Z", 60 * k)); p.prism([(.05, -.05), (.088, -.02), (.088, .02), (.05, .05)], .014, "Hierro", c=.003); p.pop()
    elif kind == "baston": pole(1.62, .034, "RobleOscuro"); p.lathe([(.020, 0), (.040, .02), (.030, .05), (.042, .075)], "Laton", n=14, m=at(X, -.077, 1.60)); p.lathe([(.01, 0), (.040, .02), (.054, .06), (.040, .10), (.004, .115)], "PocionAzul", n=18, m=at(X, -.077, 1.665))
    elif kind == "arco":
        N = 12; pts = [(X - .06 + .17 * math.sin(math.pi * k / N), -.095, .235 + 1.36 * k / N) for k in range(N + 1)]
        p.sweep(pts, [(.016 + .016 * math.sin(math.pi * k / N), .020 + .008 * math.sin(math.pi * k / N)) for k in range(N + 1)], "RobleClaro", up=(0, 1, 0), c=.004, seg=0); p.sweep([pts[0], pts[-1]], (.004, .004), "Lino", up=(0, 1, 0), n=5, seg=0); p.box((X + .11, -.095, .915), (.036, .036, .15), "CueroRojo", 2, c=.008)


def armero(seed=1, full=1.0):
    """Wall rack for ten weapons; back to the wall."""
    p = Piece("ArmeroAlmacen", seed); A = 2.7; p.label = "mueble"
    for x in (-A/2 + .05, 0, A/2 - .05):
        p.push(at(x, 0, 0) @ rot("Z", 90)); p.prism([(-.22, 0), (.22, 0), (.22, .06), (.10, .09), (-.10, .09), (-.22, .06)], .09, "RobleOscuro", c=.010); p.pop(); p.box((x, .06, .78 if x else .70), (.08, .07, 1.40 if x else 1.24), "RobleOscuro", 2, c=.011, hew=.002)
    for z, d in ((1.02, .16), (.20, .30)): p.box((0, 0, z), (A - .12, d, .05), "Roble", 0, c=.009, hew=.002)
    p.box((0, -.135, .245), (A - .14, .03, .055), "Roble", 0, c=.006); p.box((0, .06, 1.40), (A - .02, .045, .13), "Roble", 0, c=.010); p.text("ARMAS DEL GREMIO", .066, .008, "Pintura", at(0, .036, 1.40))
    for i, kind in enumerate(ARMAS):
        X = -1.19 + i * .2645; p.label = "mueble"; [p.sweep([(X + s * .045, -.07, 1.02), (X + s * .045, -.165, 1.02)], (.018, .03), "RobleOscuro", c=.004, seg=0) for s in (-1, 1)]
        if i < math.ceil(len(ARMAS) * full - 1e-6): arma(p, kind, X, i)
    return p


def perchero(seed=1):
    """Armour stand: the linen form (`maniqui`) goes on its post."""
    p = Piece("Perchero", seed); p.label = "mueble"; p.box((0, .02, .03), (.56, .46, .06), "RobleOscuro", 0, c=.012, hew=.002); p.box((0, .02, .07), (.44, .34, .022), "Roble", 0, c=.006)
    p.lathe([(.05, 0), (.045, .02), (.026, .05), (.024, .40), (.034, .44), (.024, .48), (.024, 1.40)], "RobleOscuro", n=16, m=at(0, .02, .08))
    p.label = "cabeza"; p.lathe([(.030, 0), (.034, .05), (.052, .085), (.074, .14), (.080, .19), (.066, .245), (.034, .275), (.004, .283)], "RobleClaro", n=24, m=at(0, .02, 1.45)); return p


STAND = .08
FORMA = ("Hips", "Spine", "Chest", "UpperChest", "Neck", "LeftShoulder", "RightShoulder", "LeftBust1", "LeftBust2", "RightBust1", "RightBust2")


def maniqui(kit, x, y, turn, look="C", z=0):
    """The kit without its wearer: chest, helmet or hood and skirt over a linen form cut out of the body; boots on the stand's foot."""
    import armaduras
    armaduras.guest(kit, x, y, turn, look); o = [q for q in bpy.data.collections if q.name.startswith("Figura_" + kit)][-1]; root = next(q for q in o.objects if q.type == "EMPTY"); root.location.z = STAND + z; bpy.context.view_layer.update()
    for q in list(o.objects):
        if q.type != "MESH": continue
        if q.name.startswith("pelo") or "guante" in q.name: bpy.data.objects.remove(q); continue
        if not q.name.startswith("humano"): continue
        names = [g.name for g in q.vertex_groups]; own = [names[max(v.groups, key=lambda g: g.weight).group] if v.groups else "" for v in q.data.vertices]; ev = q.evaluated_get(bpy.context.evaluated_depsgraph_get()); me = ev.to_mesh(); b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table()
        b.transform(q.matrix_world); bmesh.ops.delete(b, geom=[v for v, n in zip(list(b.verts), own) if n not in FORMA], context="VERTS"); bmesh.ops.remove_doubles(b, verts=b.verts, dist=.0008)
        skins = [m.name for m in q.data.materials]; bmesh.ops.delete(b, geom=[f for f in b.faces if "Body_00_SKIN" not in skins[f.material_index]], context="FACES")
        bmesh.ops.holes_fill(b, edges=[e for e in b.edges if e.is_boundary], sides=0)
        for f in b.faces: f.material_index = 0; f.smooth = True
        uv = b.loops.layers.uv.verify()
        for f in b.faces:
            for l in f.loops: l[uv].uv = ((l.vert.co.x + l.vert.co.y) * 2, l.vert.co.z * 2)
        n = bpy.data.meshes.new("Maniqui"); b.to_mesh(n); b.free(); ev.to_mesh_clear(); n.materials.append(linen()); d = bpy.data.objects.new("Maniqui", n); o.objects.link(d); bpy.data.objects.remove(q)


def linen():
    m = bpy.data.materials.get("LinoManiqui")
    if m: return m
    m = bpy.data.materials.new("LinoManiqui"); m.use_nodes = True; t = m.node_tree; b = next(n for n in t.nodes if n.type == "BSDF_PRINCIPLED"); b.inputs["Roughness"].default_value = .95
    src = next((n.image for q in bpy.data.materials if q.name.startswith("Lino") and q.use_nodes for n in q.node_tree.nodes if n.type == "TEX_IMAGE" and n.image), None); b.inputs["Base Color"].default_value = (.52, .42, .29, 1)
    if src: i = t.nodes.new("ShaderNodeTexImage"); i.image = src; x = t.nodes.new("ShaderNodeMix"); x.data_type = "RGBA"; x.blend_type = "MULTIPLY"; x.inputs[0].default_value = 1; x.inputs[7].default_value = (.80, .66, .48, 1); t.links.new(i.outputs[0], x.inputs[6]); t.links.new(x.outputs[2], b.inputs["Base Color"])
    return m


def poste(seed=1):
    p = Piece("PosteAlmacen", seed); y = -IN - .045; p.label = "basa"; p.stone((0, y - .02, .17), (.36, .22, .34), "Piedra", c=.028, rough=.007); p.label = "poste"; p.box((0, y, 1.76), (.22, .19, 2.88), "VigaOscura", 2, c=.018, hew=.005, seg=.35); return p


def esquina():
    p = Piece("EsquinaAlmacen", 1); p.label = "basa"; p.stone((0, 0, .17), (.40, .40, .34), "Piedra", c=.028); p.label = "poste"; p.box((0, 0, 1.76), (.25, .25, 2.88), "VigaOscura", 2, c=.020, hew=.005, seg=.35); return p


def piso():
    p = Piece("PisoAlmacen", 4); r = p.rng; n = round(L * 3.8)
    if ALM == 3:
        n, m = 11, 12
        for i in range(n):
            for j in range(m): p.box((X0 + W * (i + .5) / n, L * (j + .5) / m, -.02), (W / n - .005, L / m - .005, .04), ("Piedra", "PiedraOscura")[(i + j) % 2], 0, c=.004, hew=0, vary=.07, wear=.05, tone=(.95, 1.25)[(i + j) % 2])
        return p
    for i in range(n):
        x = X0
        while x < X1 - .01: e = min(X1, x + r.uniform(1.7, 3.1)); e = X1 if X1 - e < .7 else e; p.box(((x + e) / 2, L * (i + .5) / n, -.017), (e - x - .003, L / n - .004, .032), "Piso", 0, c=.004, hew=.0012, vary=.15, wear=-.25); x = e
    return p


def techo():
    p = Piece("TechoAlmacen", 5); z = lambda y: D.RIDGE - (D.RIDGE - D.WALL_TOP) * abs(y - L/2) / (L/2)
    p.label = "tabla"; n = round(L * 2.2); slope = math.hypot(L/2, D.RIDGE - D.WALL_TOP); up = Vector((0, D.RIDGE - D.WALL_TOP, L/2)).normalized(); m = round((W - .8) / 1.24)
    for s in (-1, 1):
        for i in range(n): f = (i + .5) / n; y = L/2 + s * L/2 * f; p.sweep([(X0, y, z(y) + .02), (X1, y, z(y) + .02)], (slope / n - .004, .03), "Tablazon", up=(0, s * up.y, up.z), c=.003, hew=.001, vary=.16)
        p.sweep([(X0, L/2 + s * L/4, z(L/4) + .06), (X1, L/2 + s * L/4, z(L/4) + .06)], (slope, .02), "Tablazon", up=(0, s * up.y, up.z), c=.001, seg=0)   # no light between the boards
        for i in range(m + 1): x = X0 + .4 + i * (W - .8) / m; p.beam((x, L/2, D.RIDGE - .06), (x, L/2 + s * (L/2 - .02), D.WALL_TOP - .06), .10, .13, "VigaOscura", c=.012, hew=.004)
    p.label = "viga"; p.beam((X0, L/2, D.RIDGE - .12), (X1, L/2, D.RIDGE - .12), .15, .20, "VigaOscura", c=.014, hew=.004); big = .04 * (ALM > 1)
    for x in BEAMS: p.beam((x, .05, 3.06), (x, L - .05, 3.06), .18 + big, .20 + big, "VigaOscura", c=.016, hew=.005); p.beam((x, L/2, 3.14), (x, L/2, D.RIDGE - .18), .15, .15, "VigaOscura", up=(0, 1, 0), c=.014, hew=.004)
    for x in (X0, X1): p.label = "hastial"; p.push(at(x, L/2, D.WALL_TOP) @ rot("Z", 90)); p.prism([(-L/2, 0), (L/2, 0), (0, D.RIDGE - D.WALL_TOP)], .40, "Revoque", c=.001, vary=0); p.pop()
    return p


def pilar():
    """Post under the tie beam of the largest room."""
    p = Piece("PilarAlmacen", 6); p.label = "basa"; p.stone((0, 0, .11), (.50, .50, .22), "Piedra", c=.03, rough=.006); p.label = "poste"; p.box((0, 0, 1.57), (.26, .26, 2.74), "VigaOscura", 2, c=.030, hew=.005, seg=.4); p.box((0, 0, .36), (.29, .29, .05), "Hierro", 0, c=.006, hew=0)
    for s in (-1, 1): p.sweep([(0, s * (.10 + .62 * (1 - math.cos(k / 6 * math.pi / 2))), 2.28 + .68 * math.sin(k / 6 * math.pi / 2)) for k in range(7)], (.13, .13), "VigaOscura", up=(1, 0, 0), c=.014, hew=.003, seg=.3)
    return p


def cuarto():
    S.put("Edificio", "PisoAlmacen" + KEY, piso); S.put("Techo", "TechoAlmacen" + KEY, techo)
    put = lambda k, w, v, x, y, t: S.put("Edificio", f"Muro_{k}_{w}m_{v}", lambda: E.wall(w, k, 1 + v), x, y, 0, t)
    post = lambda x, y, t: S.put("Edificio", "PosteAlmacen", poste, x, y, 0, t); far = [] if ALM == 1 else [(-4.5, 2, "liso")]
    for x, w, k in far + [(-2.5, 2, "liso"), (0, 3, "puerta"), (2.5, 2, "liso")]: put(k, w, 0, x, 0, 180)
    for x, w, k in ((-2.5, 2, "liso"), (0, 3, "ventana"), (2.5, 2, "liso")) if ALM == 1 else ((-4, 3, "liso"), (-1, 3, "ventana"), (2, 3, "liso")): put(k, w, 1, x, L, 0)
    side = {1: ((1.5, 3), (4.0, 2)), 2: ((1.0, 2), (3.5, 3), (6.0, 2)), 3: ((1.0, 2), (3.5, 3), (6.5, 3), (9.0, 2))}[ALM]
    for x, t in ((X0, 90), (X1, -90)):
        for y, w in side: put("liso", w, 0, x, y, t)
        for y, w in side[:-1]: post(x, y + w / 2, t)
    for x in (-1.5, 1.5) if ALM == 1 else (-3.5, -1.5, 1.5): post(x, 0, 180)
    for x in (-1.5, 1.5) if ALM == 1 else (-2.5, .5): post(x, L, 0)
    for x in (X0 + IN + .06, X1 - IN - .06):
        for y in (IN + .06, L - IN - .06): S.put("Edificio", "EsquinaAlmacen", esquina, x, y)
    if ALM == 3: [S.put("Techo", "PilarAlmacen", pilar, x, 4.9) for x in BEAMS]


BACK = IN + D.COPING   # nothing stands closer to the wall's middle line than its coping
PUESTOS = [(("placas", "cuero", "tela")[i % 3], X1 - .88, 1.05 + i) for i in range({1: 3, 2: 4, 3: 8}[ALM])]
MESA = 0 if ALM == 1 else -1


def muebles(full):
    y = L - .455 - SHELF_D/2   # in front of the wall's posts
    shelves = [(-1.96, y, 0, 0), (1.96, y, 0, 5)] if ALM == 1 else [(-3.98, y, 0, 0), (1.98, y, 0, 5)] + [(-1.9 + s * (SHELF_D/2 + .004), q, 90 * s, 3 + 4 * (s > 0)) for q in ((3.4,) if ALM == 2 else (3.05, 6.75)) for s in (-1, 1)]   # the islands stand back to back
    for x, q, t, f in shelves: S.put("Muebles", f"EstanteAlmacen_{f}", lambda: estante(1 + f, full, f), x, q, 0, t)
    for q in {1: (1.95,), 2: (1.88, 4.62), 3: (1.88, 4.66, 7.44)}[ALM]: S.put("Muebles", "ArmeroAlmacen", lambda: armero(1, full), X0 + BACK + (.225 if ALM == 1 else .29), q, 0, 90)
    for k, x, y_ in PUESTOS: S.put("Muebles", "Perchero", perchero, x, y_, 0, -90)
    S.put("Muebles", "MesaAlmacen", lambda: M.mesa(1.5, .7, 6, "MesaAlmacen"), MESA, L - BACK - .37); S.put("Muebles", "VajillaAlmacen", mesa_cosas, MESA, L - BACK - .37)
    for i, (x, y_, z, t) in enumerate(((-2.02, .80, 0, 4), (-2.05, .78, None, 24))): S.put("Muebles", "Caja", M.caja, x, y_, max(v.co.z for v in S.MESH["Caja"].data.vertices) if z is None else z, t)
    S.put("Muebles", "Barril", M.barril, 1.40, .76, 0, 30)
    if ALM > 1: S.put("Muebles", "LamparaAlmacen" + KEY, lambda: M.lampara(1, D.RIDGE - .22 - 3.0), -.35, L/2, D.RIDGE - .22)
    for i, (k, x, y_) in enumerate(PUESTOS):
        if i < math.ceil(len(PUESTOS) * full - 1e-6): maniqui(k, x, y_, -90)


def mesa_cosas():
    p = Piece("VajillaAlmacen", 8); z = .75; M.farol(p, -.52, .10, z, .36, w=22); M.abierto(p, .02, .02, z, 0, .46, .32); M.pluma(p, .38, .06, z, 20); M.bolsa(p, .58, .12, z, 1.0); M.lingote(p, .55, -.15, z, 14); return p


VIEWS = {"almacen": ((.25, .40, 1.70), (-.05, 4.6, 1.20), 78), "almacen_armaduras": ((-.35, 2.35, 1.55), (2.7, 2.05, 1.0), 52), "almacen_armas": ((.35, 2.2, 1.55), (-3.0, 1.9, 1.0), 52), "almacen_estante": ((-.55, 2.35, 1.55), (-2.05, 4.5, 1.12), 58), "grande": ((1.15, .45, 1.95), (-1.7, 6.2, 1.10), 82), "grande_fondo": ((1.7, L - 1.35, 1.9), (-2.0, 1.2, 1.05), 80)}


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []; opt = dict(q.split("=") for q in a if "=" in q)
    if "ver" not in a:
        bpy.ops.wm.read_factory_settings(use_empty=True); cuarto(); S.put("Muebles", "FarolPared", M.farol_pared, -1.5, IN + D.POST, 0, 180); S.put("Muebles", "FarolPared", M.farol_pared, 1.5, IN + D.POST, 0, 180)
        if ALM > 1: [S.put("Muebles", "FarolPared", M.farol_pared, X1 - IN - D.POST, q, 0, -90) for q in ((5,) if ALM == 2 else (2, 5, 8))]
        if D.MODO == "lleno": muebles(M.SURTIDO)
        S.lamps(); obs = [o for o in bpy.data.objects if o.type == "MESH" and "pieza" in o]; tris = lambda o: sum(len(q.vertices) - 2 for q in o.data.polygons); print("TRIS", sum(map(tris, obs)), {k: tris(o) for k, o in S.MESH.items()})
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(S.OUT, f"almacen{KEY}_{D.MODO}{'' if M.SURTIDO == 1 else '_poco'}{'_' + piezas.CALIDAD if piezas.TOL else ''}.blend"), compress=False)
    else:
        luz.engine(int(opt.get("s", 64))); luz.world(2.6); s = bpy.context.scene; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"; s.view_settings.exposure = float(opt.get("ev", 0))
        luz.area(((X0 + X1) / 2, L/2, 2.9), ((X0 + X1) / 2, L/2, 0), L * .52, float(opt.get("fill", 240)) * W * L / 35, (1, .93, .82)); luz.area((MESA, L + .7, 2.3), (MESA, 2, .6), 1.6, 160 * L / 5, (.82, .91, 1))
        luz.area(((X0 + X1) / 2, L/2, .06), ((X0 + X1) / 2, L/2, 3), L * .64, 90 * W * L / 35, (1, .88, .74)); q = Piece("Afuera"); q.box((0, -.6, 1.5), (4, .1, 3.4), "VigaOscura", 0); q.finish()   # the hall is behind the door: no daylight round it
        if "gente" in a: import figuras; figuras.people([("jefe", -.75, 2.75, 150)])
        for n in [q for q in a if q in VIEWS] or list(VIEWS): luz.camera(*VIEWS[n]); luz.render(os.path.join(opt.get("dir", os.path.join(piezas.ROOT, "docs", "galeria", "gremio_nuevo")), n + ".jpg"), int(opt.get("px", 1920)), int(opt.get("px", 1920)) * 9 // 16)
