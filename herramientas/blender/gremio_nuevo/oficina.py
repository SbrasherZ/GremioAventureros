"""The Boss's corner, made with the same wall modules: desk, chair, visitors. blender -b --factory-startup --python oficina.py -- [view ...] [px=] [s=]"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import piezas, distribucion as D, edificio as E, muebles as M, escena as S, luz, figuras

DESK, CHAIR = (0, 0), (0, .86)  # the chair's front (-Y) looks at the desk; drawers and knee room on its side
VIEWS = {"jefe": ((-2.2, -3.0, 1.70), (.12, .9, 1.22), 54), "jefe_atras": ((2.35, 2.1, 1.75), (-.35, -.35, .70), 54), "jefe_silueta": ((0, -3.6, 1.45), (0, .6, 1.05), 46)}


def build():
    p = piezas.Piece("PisoOficina", 2); r = p.rng
    for i in range(30):
        y = -4.0
        while y < 2.5: e = min(2.5, y + r.uniform(1.9, 3.4)); p.box((-3.675 + i * .245, (y + e) / 2, -.017), (.241, e - y - .003, .032), "Piso", 1, c=.004, hew=.0012, vary=.15, wear=-.25); y = e
    p.finish()
    for i, (x, k, v) in enumerate(((-3, "ventana", 0), (0, "liso", 1), (3, "ventana", 1))): S.put("Edificio", f"Muro_{k}_3m_{v}", lambda: E.wall(3, k, 1 + v), x, 2.75, 0, 0)
    for x in (-1.5, 1.5): S.put("Edificio", "PieDerecho", E.pie_derecho, x, 2.75); S.put("Muebles", "FarolPared", M.farol_pared, x, 2.5 - D.POST)
    for x, t in ((-3.75, 90), (3.75, -90)):
        for i in range(2): S.put("Edificio", "Muro_liso_3m_0", lambda: E.wall(3, "liso", 1), x, 1.0 - 3 * i, 0, t)
        S.put("Edificio", "PieDerecho", E.pie_derecho, x, -.5, 0, t)
    for x in (-3, 0, 3): S.put("Edificio", f"Muro_{'porton' if x == 0 else 'liso'}_3m_0", lambda: E.wall(3, "porton" if x == 0 else "liso", 1), x, -3.75, 0, 180)
    p = piezas.Piece("Techito", 3); [p.beam((-3.6 + i * 1.2, -4, 4.30), (-3.6 + i * 1.2, 2.6, 4.30), .16, .2) for i in range(7)]; [p.box((0, -3.9 + i * .3, 4.42), (7.4, .29, .03), "Tablazon", 0) for i in range(22)]; p.finish()
    S.put("Muebles", "EscritorioJefe", M.escritorio, *DESK); S.put("Muebles", "SillonJefe", M.silla_jefe, *CHAIR)
    for x, t in ((-.62, 180 + 7), (.62, 180 - 5)): S.put("Muebles", "Silla", M.silla, x, -1.12, 0, t)
    S.put("Muebles", "Estanteria", M.estanteria, -3.5 + D.COPING + .19, .4, 0, 90)
    S.put("Muebles", "Estandarte", M.estandarte, -.78, 2.44, 3.86); S.put("Muebles", "Estandarte", M.estandarte, .78, 2.44, 3.86)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]; opt = dict(q.split("=") for q in a if "=" in q)
    bpy.ops.wm.read_factory_settings(use_empty=True); build(); S.lamps(); luz.engine(int(opt.get("s", 96))); luz.world(1.4); bpy.context.scene.view_settings.exposure = .3
    bpy.context.view_layer.update(); o = next(o for o in S.COL["Muebles"].objects if o["pieza"] == "SillonJefe"); v = [o.matrix_world @ q.co for q in o.data.vertices]; hi = [q.y for q in v if q.z > 1.0]
    print("SILLON respaldo", round(sum(hi) / len(hi), 2), "asiento", CHAIR[1], "escritorio", DESK[1], "->", "mira al escritorio" if sum(hi) / len(hi) > CHAIR[1] > DESK[1] else "AL REVES", "| luz al escritorio", round(min(q.y for q in v) - 1.05 / 2, 3))
    luz.area((.5, -2.2, 3.7), (0, 0, .5), 3.0, 260, (1, .90, .78)); luz.area((2.8, 0, 3.0), (0, 0, .8), 1.5, 60, (1, .8, .6))
    if "gente" in a: figuras.people([("jefe", 1.75, .75, -55)])
    for n in [q for q in a if q in VIEWS] or list(VIEWS): luz.camera(*VIEWS[n]); luz.render(os.path.join(opt.get("dir", os.path.join(piezas.ROOT, "docs", "galeria", "gremio_nuevo")), n + ".jpg"), int(opt.get("px", 1920)), int(opt.get("px", 1920)) * 9 // 16)
