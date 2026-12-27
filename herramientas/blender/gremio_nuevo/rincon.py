"""The same corner in the two looks: same pieces, camera and light. The look comes from the variable ESTILO (A or B).
ESTILO=A blender -b --factory-startup --python rincon.py -- [view ...] [px=]      -> salida/rincon/<view>_<look>.png
"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy
from mathutils import Vector
import piezas, distribucion as D, edificio as E, muebles as M, escena as S, luz, figuras, estilos

VIEWS = {"rincon": ((-1.15, -3.75, 1.62), (.02, 1.3, 1.10), 47), "mesa": ((-2.0, -1.5, 1.45), (-.55, .85, .72), 40), "mostrador": ((.35, -1.25, 1.50), (1.95, 1.0, 1.05), 44), "cara": ((.02, -1.05, 1.52), (.55, 1.0, 1.36), 24)}
TABLE = (-.75, .75); BACK = 2.75  # middle line of the back wall


def build():
    p = piezas.Piece("PisoRincon", 2); r = p.rng
    for i in range(30):
        y = -4.6
        while y < 2.5: e = min(2.5, y + r.uniform(1.9, 3.4)); p.box((-4.30 + i * .245, (y + e) / 2, -.017), (.241, e - y - .003, .032), "Piso", 1, c=.004, hew=.0012, vary=.15, wear=-.25 if piezas.ESTILO != "B" else .10); y = e
    p.sheet(lambda u, v: (-4.6 + u * 7.8, -4.6 + v * 7.2, -.040), 1, 1, "Carbon", thick=.004); p.finish()
    S.put("Edificio", "Muro_ventana_3m_0", lambda: E.wall(3, "ventana", 1), -.75, BACK); S.put("Edificio", "Muro_liso_205", lambda: E.wall(2.05, "liso", 1), 1.775, BACK); S.put("Edificio", "Muro_liso_2m_0", lambda: E.wall(2, "liso", 1), -3.25, BACK)
    for x in (-2.25, .75): S.put("Edificio", "PieDerecho", E.pie_derecho, x, BACK)
    for y in (1.0, -2.0): S.put("Edificio", "Muro_liso_3m_0", lambda: E.wall(3, "liso", 1), 3.05, y, 0, -90); S.put("Edificio", "Muro_liso_3m_0", None, -4.5, y, 0, 90)
    S.put("Edificio", "PosteEsquina", E.esquina, -4.25, 2.5); S.put("Edificio", "PosteEsquina", E.esquina, 2.80, 2.5, 0, -90)
    for x, t in ((3.05, -90), (-4.5, 90)): S.put("Edificio", "PieDerecho", E.pie_derecho, x, -.5, 0, t)
    S.put("Techo", "Carrera", lambda: E.viga(6.0, .24, .28, "Carrera"), TABLE[0] + .4, TABLE[1], 4.1)
    S.put("Muebles", "Mesa", M.mesa, *TABLE)
    for sx, sy, t in ((-.42, 1, 3), (.42, 1, -5), (-.42, -1, 184), (.44, -1.16, 171)): S.put("Muebles", "Silla", M.silla, TABLE[0] + sx, TABLE[1] + sy * D.CHAIR_OUT, 0, t)
    S.put("Muebles", "Mostrador", lambda: M.mostrador(2, 2.9, bays=3, short=True), 1.90, .55, 0, -90)
    S.put("Muebles", "LamparaRueda", lambda: M.lampara(1, 1.42), TABLE[0] + .1, TABLE[1], 3.82); S.put("Muebles", "FarolPared", M.farol_pared, .75, BACK - .25 - D.POST)
    S.put("Muebles", "Vajilla", lambda: M.bandeja_mesa(2, [("vela", .06, .02, 0), ("jarra", -.55, .22, 60), ("jarra", .34, -.24, 220), ("plato", .52, .18, 0), ("bolsa", -.62, -.16, 0), ("jarron", -.18, .10, 0)]), *TABLE)
    S.put("Muebles", "Estandarte", M.estandarte, 1.75, 2.456, 3.72); S.put("Muebles", "Barril", M.barril, -2.75, 2.02, 0, 15)


if __name__ == "__main__":
    a = sys.argv[sys.argv.index("--") + 1:]; opt = dict(q.split("=") for q in a if "=" in q); look = piezas.ESTILO; s = bpy.context.scene
    bpy.ops.wm.read_factory_settings(use_empty=True); s = bpy.context.scene; build(); S.WATTS = .9; S.lamps(); luz.engine(cycles=False); s.eevee.taa_render_samples = int(opt.get("s", 64)); s.eevee.use_raytracing = True; s.eevee.use_fast_gi = True; s.eevee.shadow_ray_count = 2
    s.view_settings.view_transform = "Khronos PBR Neutral"; s.view_settings.look = "None"; s.view_settings.exposure = 0
    figuras.people([("arquera", .42, 1.05, -28), ("recepcionista", 2.62, .35, -90)]); estilos.people()
    for o in bpy.data.objects:  # the left side is open to the sun: the camera needs that wall, the light does not
        if o.get("pieza") and o.location.x < -3.7: o.visible_shadow = False
    w = bpy.data.worlds.new("Aire"); s.world = w; w.use_nodes = True; w.node_tree.nodes["Background"].inputs[0].default_value = (.80, .84, 1.0, 1); w.node_tree.nodes["Background"].inputs[1].default_value = .26
    sun = bpy.data.lights.new("Sol", "SUN"); sun.energy, sun.angle, sun.color = 3.3, math.radians(3), (1, .90, .74); o = bpy.data.objects.new("Sol", sun); o.rotation_euler = Vector((.95, .72, -1.0)).to_track_quat("-Z", "Y").to_euler(); s.collection.objects.link(o)
    p = piezas.Piece("Cielo"); p.sheet(lambda u, v: (-2.4 + u * 3.4, 3.6, .8 + v * 2.6), 1, 1, "Papel", thick=.001); sky = p.finish(); m = bpy.data.materials.new("CieloAfuera"); m.use_nodes = True; b = m.node_tree.nodes["Principled BSDF"]; b.inputs["Base Color"].default_value = (0, 0, 0, 1); b.inputs["Emission Color"].default_value = (.55, .74, 1, 1); b.inputs["Emission Strength"].default_value = .95; sky.data.materials[0] = m
    out = os.path.join(piezas.HERE, "salida", "rincon"); os.makedirs(out, exist_ok=True)
    if "blend" in a: bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out, f"rincon_{look}.blend")); sys.exit()
    px = int(opt.get("px", 1600)); s.render.image_settings.file_format = "PNG"
    for n in [q for q in a if q in VIEWS] or ["rincon"]: luz.camera(*VIEWS[n]); luz.render(os.path.join(out, f"{n}_{look}.png"), px, px * 9 // 16)
