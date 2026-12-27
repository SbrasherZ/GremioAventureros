"""Builds the sample hall in Blender and saves salida/gremio_nuevo.blend.
blender -b --factory-startup --python escena.py            everything
"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector, Matrix
import piezas, distribucion as D, edificio as E, muebles as M, luz

OUT = os.path.join(piezas.HERE, "salida"); os.makedirs(OUT, exist_ok=True)
COL = {}


def col(name):
    if name not in COL: COL[name] = bpy.data.collections.new(name); bpy.context.scene.collection.children.link(COL[name])
    return COL[name]


MESH = {}


def put(where, key, build, x=0, y=0, z=0, turn=0):
    """One object of piece `key` (its mesh is shared by every copy)."""
    if key not in MESH: MESH[key] = build().finish(link=False)
    a = MESH[key]; o = a.copy(); o.name = key; o.location = (x, y, z); o.rotation_euler = (0, 0, math.radians(turn))
    o["pieza"] = key; col(where).objects.link(o)
    return o


WATTS = 1.5


def lamps():
    """Point lights where each piece says its flames are."""
    bpy.context.view_layer.update()
    for o in [o for o in bpy.data.objects if o.type == "MESH" and len(o.get("luces", []))]:
        for i, (x, y, z, w, r) in enumerate(o["luces"]):
            l = bpy.data.lights.new("Luz_" + o.name, "POINT"); l.energy = w * WATTS; l.shadow_soft_size = r; l.color = (1, .62, .33) if "Chimenea" in o.name else (1, .78, .55)
            q = bpy.data.objects.new(l.name, l); q.location = o.matrix_world @ Vector((x, y, z)); col("Luces").objects.link(q)


def building():
    put("Edificio", "Piso", E.piso)
    sides = {"sur": lambda m: (m, D.Y0, 180), "norte": lambda m: (m, D.Y1, 0), "oeste": lambda m: (D.X0, m, 90), "este": lambda m: (D.X1, m, -90)}
    for side, mods in D.WALLS.items():
        for i, (a, b, kind) in enumerate(mods):
            w = b - a; v = i % 2 if kind in ("liso", "ventana") else 0; x, y, t = sides[side]((a + b) / 2)
            put("Edificio", f"Muro_{kind}_{w}m_{v}", lambda: E.wall(w, kind, 1 + v), x, y, 0, t)
            if i: x, y, t = sides[side](a); put("Edificio", "PieDerecho", E.pie_derecho, x, y, 0, t)
    for sx, sy in ((-1, -1), (1, -1), (1, 1), (-1, 1)):  # corner posts
        put("Edificio", "PosteEsquina", corner, sx * (9 - .30), D.YC + sy * (9 - .30))
    for x, t in ((D.X0, 90), (D.X1, -90)): put("Edificio", "Hastial", E.hastial, x, D.YC, 0, t)
    for x in D.TRUSS_X:
        put("Techo", "Cercha", E.cercha, x, D.YC)
        for y in D.POST_Y: put("Techo", "Pilar", E.pilar, x, y, 0, 0 if y < D.YC else 180)
    top = D.roof(D.POST_Y[0]) - .17
    for x in (-6, 0, 6):
        for y in D.POST_Y: put("Techo", "Carrera", lambda: E.viga(6.0, .24, .28, "Carrera"), x, y, top)
        put("Techo", "Cumbrera", lambda: E.viga(6.0, .18, .24, "Cumbrera"), x, D.YC, D.RIDGE - .17)
        for off in (-6.6, -2.45, 2.45, 6.6): put("Techo", "Carrera", lambda: E.viga(6.0, .24, .28, "Carrera"), x, D.YC + off, D.roof(D.YC + off) - .17)
        for m in (False, True):   # the south slope is open under its two dormers, both under the lantern
            hole = ("linterna", 0, D.LANTERN_D) if x == 0 else ("lucarna", *D.DORMER_D) if not m else ("", 0, 0)
            put("Techo", f"Tablazon_{hole[0]}{int(m)}", lambda: E.tablazon(6.0, 1 + int(m), hole[1:]), x, D.YC, D.RIDGE, 180 if m else 0)
    for x in D.DORMER_X: put("Techo", "Lucarna", E.lucarna, x, D.YC)
    put("Techo", "Linterna", E.linterna, 0, D.YC)
    for i in range(18):
        x = -8.5 + i
        for t in (0, 180): put("Techo", f"Cabio_{i % 3}", lambda: E.cabio(1 + i % 3), x, D.YC, D.RIDGE, t)


def corner():
    p = piezas.Piece("PosteEsquina", 3); p.label = "basa"; p.stone((0, 0, .17), (.46, .46, .34), "Piedra", c=.028); p.label = "poste"; p.sweep([(0, 0, .34), (0, 0, D.WALL_TOP)], (.30, .30), "VigaOscura", up=(0, 1, 0), c=.022, hew=.006, seg=.4); return p


PIECES = {"mesa_larga": ("MesaLarga", lambda: M.mesa(2.6, .85, 4, "MesaLarga")), "mesa": ("Mesa", M.mesa), "silla": ("Silla", M.silla), "banco": ("Banco", M.banco), "mostrador": ("Mostrador", M.mostrador), "tablon": ("TablonMisiones", M.tablon),
          "estanteria": ("Estanteria", M.estanteria), "barril": ("Barril", M.barril), "armero": ("Armero", M.armero), "sillon_hogar": ("SillonHogar", lambda: M.silla_jefe(5, "SillonHogar", False, "CueroRojo")), "mesita": ("Mesita", M.mesita), "buzon": ("Buzon", M.buzon), "mapa": ("MapaRegion", M.mapa)}


def counter():
    put("Muebles", "Mostrador", lambda: M.mostrador(2, D.COUNTER_L, bays=D.COUNTER_BAYS, shop=D.SHOP_BAYS, level=D.NIVEL), *D.COUNTER); put("Muebles", "CartelMostrador" if D.NIVEL == 1 else "PorticoMostrador", lambda: M.portico(1, D.COUNTER_L + .44, D.COUNTER_L / 2 - .08 - D.BAY * D.SHOP_BAYS, D.NIVEL), D.COUNTER[0], D.COUNTER[1] - .02)


def torches(every=True):
    """The four fixed lights of the building; the rest are the player's."""
    for x, y, t in ((D.IX0 + D.POST, 4.0, 90), (D.IX1 - D.POST, 2.0, -90), (3.0, D.IY0 + D.POST, 180), (-3.0, D.IY0 + D.POST, 180)) + (((D.IX0 + D.POST, 1.0, 90), (D.IX1 - D.POST, -1.0, -90), (-6.0, D.IY1 - D.POST, 0), (6.0, D.IY1 - D.POST, 0)) if every else ()): put("Muebles", "FarolPared", M.farol_pared, x, y, 0, t)


def furniture():
    put("Edificio", "Chimenea", E.chimenea, D.IX0, D.HEARTH_Y, 0, 90); put("Muebles", "PilaLena", E.lena, D.IX0 + .30, 6.28, 0, 90); torches()
    for n, x, y, t in [q for q in D.FURNITURE if q[0] != "mostrador"] + D.chairs(): k, f = PIECES[n]; put("Muebles", k, f, x, y, 0, t)
    put("Muebles", "AlfombraNave", M.alfombra, -.5, 3.45)
    for x, y, z, t in ((7.35, 12.5, 0, 8), (7.38, 12.48, None, 31), (6.72, 13.38, 0, -4)): put("Muebles", "Caja", M.caja, x, y, max(v.co.z for v in MESH["Caja"].data.vertices) if z is None else z, t)
    (lx, ly), (ax, ay), (bx, by) = D.T_LONG, D.T_A, D.T_B
    put("Muebles", "VajillaLarga", lambda: M.bandeja_mesa(1, [("vela", 0, .02, 0), ("mapa", .62, .04, 6), ("jarra", .20, -.26, 40), ("jarra", -.45, .27, 200), ("jarra", -.86, -.22, 90), ("plato", -.62, -.20, 0), ("plato", -.10, .24, 0), ("jarron", -.33, -.02, 0), ("bolsa", 1.05, .27, 0)]), lx, ly, 0, 90)
    put("Muebles", "VajillaA", lambda: M.bandeja_mesa(2, [("vela", 0, 0, 0), ("jarra", -.55, .22, 60), ("jarra", .34, -.24, 220), ("plato", .52, .20, 0), ("dados", -.34, -.10, 0), ("bolsa", -.60, -.14, 0)]), ax, ay)
    put("Muebles", "VajillaB", lambda: M.bandeja_mesa(3, [("vela", .05, .04, 0), ("jarra", -.50, -.20, 10), ("jarra", .62, .16, 120), ("plato", -.40, .20, 0), ("jarron", .30, -.05, 0)]), bx, by)
    put("Muebles", "VajillaMesita", mesita_things, -6.05, 9.0)
    for x, y in ((0, 5.0), (-6.0, D.POST_Y[0]), (6.0, D.POST_Y[0])): # chandeliers from the ridge and the plates
        z = (D.RIDGE - .17 - .24) if y == 5 else D.roof(y) - .17 - .28; drop = z - (3.55 if y == 5 else 3.25); put("Muebles", f"LamparaRueda_{drop:.2f}", lambda: M.lampara(1, drop), x, y, z)
    for x in D.TRUSS_X:  # banners hang flat under the ties, facing the nave
        for y in (3.45, 6.55): put("Muebles", "Estandarte", M.estandarte, x, y, 4.575, 90 if x < 0 else -90)
    for x in (.02, 1.38): put("Muebles", "SeparadorFila", M.separador, x, 9.75, 0, 90)


def mesita_things():
    p = piezas.Piece("VajillaMesita", 9); z = .50; M.jarra(p, -.12, .08, z, 200); M.jarra(p, .12, -.10, z, 20); M.libro(p, .06, .12, z, .15, .21, .035, 25, "CueroAzul"); return p


if __name__ == "__main__":
    bpy.ops.wm.read_factory_settings(use_empty=True)
    building()
    if D.MODO != "vacio": counter()
    if D.MODO == "lleno": furniture()
    else: torches(False)
    lamps()
    tris = lambda o: sum(len(p.vertices) - 2 for p in o.data.polygons); obs = [o for o in bpy.data.objects if o.type == "MESH" and o.users_collection]
    print("TRIS unicos", sum(tris(o) for o in MESH.values()), "en escena", sum(tris(o) for o in obs), "objetos", len(obs)); print({k: tris(o) for k, o in sorted(MESH.items())})
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT, "gremio_nuevo.blend" if D.MODO == "lleno" else f"gremio_{D.MODO}{D.NIVEL if D.MODO == 'mostrador' else ''}.blend")[:-6] + ("_" + piezas.CALIDAD if piezas.TOL else "") + ".blend", compress=False)
