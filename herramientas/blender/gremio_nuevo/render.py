"""Pictures of the saved hall. blender -b salida/gremio_nuevo.blend --python render.py -- [view ...] [px=1920] [s=samples] [eevee]"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import luz, piezas, distribucion as D

VIEWS = {  # from, to, vertical field of view
    "entrada": ((-0.5, -3.45, 1.72), (-0.5, 8, 2.05), 66),
    "puerta_juego": ((-7, -2.5, 1.7), (2, 9, 1.0), 65),        # today's «salon_desde_la_puerta»
    "mostrador_juego": ((-0.9, 12.7, 1.72), (1.3, 8.45, 1.37), 60),  # today's «salon_High_ahora»
    "mostrador": ((0.75, 6.2, 1.70), (-1.15, 12.2, 1.62), 52),
    "mesas": ((3.75, 0.15, 1.68), (6.5, 4.6, .80), 56),
    "chimenea": ((-3.75, 7.0, 1.60), (-8.4, 9.25, 1.42), 56),
    "tablon": ((3.6, 8.6, 1.68), (8.75, 6.3, 1.75), 66),
    "techo": ((1.9, -2.9, 1.7), (-1.5, 7.5, 5.0), 72),
    "armaduras": ((1.25, -.85, 1.42), (2.15, 3.1, 1.02), 38),
    "recepcion": ((-.35, 5.7, 1.72), (-.55, 12.0, 1.62), 56),
    "niveles": ((-2.35, 4.5, 1.80), (-.62, 12.0, 1.50), 47),
    "tienda": ((3.75, 9.05, 1.55), (2.05, 11.7, 1.10), 50),
    "detras": ((3.9, 13.35, 1.75), (-.9, 11.2, .95), 58),
    "larga": ((-3.5, .9, 1.65), (-6.6, 4.6, .85), 54),
    "alto": ((-7.6, -3.1, 3.9), (3.0, 9.5, .6), 62),
}
VIEWS["filas"] = ((-.65, 4.4, 2.95), (-.65, 11.7, 1.35), 30)   # straight on and without perspective: client and staff of a queue on one line
q_ = D.COUNTER[0] + D.lanes()[-1]; VIEWS["puesto"] = ((q_ - .95, D.COUNTER[1] - 3.0, 1.62), (q_ - .05, D.COUNTER[1], 1.12), 42)   # the shop end of the level built
a = sys.argv[sys.argv.index("--") + 1:]; opt = dict(q.split("=") for q in a if "=" in q); names = [q for q in a if q in VIEWS] or list(VIEWS)
px = int(opt.get("px", 1920)); luz.engine(int(opt.get("s", 96)), "eevee" not in a); luz.world(2.6)
s = bpy.context.scene; s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"; s.view_settings.exposure = float(opt.get("ev", -.05))
sun = bpy.data.lights.new("Sol", "SUN"); sun.energy, sun.angle, sun.color = 16.0, math.radians(.8), (1, .92, .80); o = bpy.data.objects.new("Sol", sun); o.rotation_euler = Vector((.52, 1.0, -.62)).to_track_quat("-Z", "Y").to_euler(); s.collection.objects.link(o)
p = piezas.Piece("Afuera"); p.sheet(lambda u, v: (-40 + 80 * u, -44 + 40 * v - .30 + .05, -.08), 1, 1, "PiedraOscura", thick=.002, tone=1.6); p.finish()
luz.area((0, 5, 6.1), (0, 5, 0), 4.0, float(opt.get("fill", 1500)) * 1.1, (.93, .96, 1)); luz.area((0, 5, .06), (0, 5, 6), 15.0, float(opt.get("fill", 1500)) * .45, (1, .88, .74))  # what the shader's ambient gives in the game
if "gente" in a:  # receptionist and master as today; the three sets in the look chosen (C)
    import figuras, armaduras; y = D.COUNTER[1]; q = [D.COUNTER[0] + l for l in D.lanes()]; staff = [("recepcionista", x, y + .82, 0) for x in q[:-1]] + [("jefe", q[-1], y + .82, 0)]
    turns = [("placas", 168), ("cuero", 186), ("arquera", 176)]; buyer = ("tela", q[-1], y - 1.25, 180); clients = [(w, x, y - 1.25, 180) for x, (w, t) in zip(q[:-1], turns)]
    WHERE = {"vacio": ([("jefe", -.5, 3.2, 0)], []), "mostrador": (staff + [c for c in clients if c[0] == "arquera"], [c for c in clients if c[0] != "arquera"] + [buyer]), "lleno": (staff, [("cuero", 1.35, 3.15, 14), ("placas", 2.35, 2.75, 0), buyer])}[D.MODO]
    figuras.people(WHERE[0])
    for q in WHERE[1]: armaduras.guest(*q)
for n in names:
    c = luz.camera(*VIEWS[n])
    if n == "filas":
        c.data.type = "ORTHO"; c.data.ortho_scale = 5.7
        for o in s.objects:
            if o.name.startswith("Cercha"): o.visible_camera = False   # the camera would cut through the roof beams
    luz.render(os.path.join(opt.get("dir", os.path.join(piezas.ROOT, "docs", "galeria", "gremio_nuevo")), n + ".jpg"), px, px * 9 // 16)
