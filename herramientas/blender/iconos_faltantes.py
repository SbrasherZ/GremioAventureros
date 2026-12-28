"""The 24 item icons that were still a letter (2026-12-28), 256x256 on transparent, from simple parts.

    blender -b --factory-startup -P iconos_faltantes.py -- <out_dir> [id ...]
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import objetos_e_iconos_v027 as k  # noqa: E402

box, cyl, sph, torus = k.box, k.cyl, k.sph, k.torus
PI = math.pi


def c(name, r, g, b, metal=0.0, rough=0.6, glow=0.0):
    return k.mat(name, (r, g, b, 1), metal, rough, (r, g, b, 1) if glow else None, glow)


def slab(outline, thick, material, y=0.0, bevel=0.02):
    """A flat shape in the XZ plane, facing the camera."""
    bm = bmesh.new()
    f = bm.faces.new([bm.verts.new((x, y, z)) for x, z in outline])
    top = bmesh.ops.extrude_face_region(bm, geom=[f])
    bmesh.ops.translate(bm, vec=(0, -thick, 0), verts=[v for v in top["geom"] if isinstance(v, bmesh.types.BMVert)])
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces)
    if bevel:
        bmesh.ops.bevel(bm, geom=list(bm.edges), offset=bevel, segments=2, affect="EDGES", clamp_overlap=True)
    me = bpy.data.meshes.new("l")
    bm.to_mesh(me)
    bm.free()
    o = bpy.data.objects.new("l", me)
    o.data.materials.append(material)
    bpy.context.collection.objects.link(o)
    return o


def tube(points, radii, material, segs=10):
    """A bent, tapering tube: claws, antlers, stems."""
    out = []
    for i in range(len(points) - 1):
        a, b = Vector(points[i]), Vector(points[i + 1])
        out.append(cyl(radii[i], radii[i + 1], (b - a).length, segs, (a + b) / 2, (b - a).to_track_quat("Z", "Y").to_euler(), material))
        if radii[i + 1] > 0.004:
            out.append(sph(radii[i + 1], segs, b, material=material))
    return out


def hide(col, back, notch):
    """A stretched pelt: four legs, neck and tail."""
    pts = [(0, .56), (.14, .50), (.20, .36), (.44, .50), (.54, .40), (.40, .22), (.34, 0), (.40, -.22), (.56, -.42), (.44, -.52), (.20, -.36), (.07, -.42), (0, -.62)]
    pts += [(-x, z) for x, z in reversed(pts[1:-1])]
    rnd = random.Random(notch)
    small = [(x * .84 + rnd.uniform(-.01, .01), z * .84) for x, z in pts]
    return [slab(pts, .05, back), slab(small, .03, col, y=-.05)]


def book(cover, emblem):
    page, gold = c("page", .90, .84, .68), c("gold", .85, .60, .18, .9, .3)
    out = [box((.72, .20, .94), bevel=.03, material=cover), box((.68, .15, .88), (.04, 0, 0), bevel=.01, material=page), box((.74, .05, .96), (0, -.095, 0), bevel=.02, material=cover)]
    out += [box((.05, .24, .97), (-.35, 0, 0), bevel=.02, material=gold)]
    out += [box((.10, .07, .10), (x, -.10, z), bevel=.015, material=gold) for x in (-.27, .32) for z in (-.43, .43)]
    return out + emblem(gold, -.14)


def e_hammer(m, y):
    return [box((.07, .05, .42), (.02, y, -.04), (0, .5, 0), .01, m), box((.32, .08, .15), (.13, y, .15), (0, .5, 0), .02, m)]


def e_knife(m, y):
    return [slab([(-.05, -.02), (.06, -.02), (.06, .22), (-.05, .34)], .04, m, y + .02, .006), box((.09, .05, .24), (0, y, -.16), bevel=.02, material=m)]


def e_needle(m, y):
    return [cyl(.004, .025, .52, 8, (.0, y, .0), (0, .6, 0), m), torus(.045, .014, (.16, y, .23), (PI / 2, 0, 0), m)] + tube([(.16, y, .23), (.05, y, .28), (-.12, y, .18), (-.16, y, .02), (-.06, y, -.06)], [.012] * 5, m)


def e_flask(m, y):
    return [sph(.17, 18, (0, y, -.07), (1, .3, 1), m), cyl(.05, .05, .20, 12, (0, y, .13), material=m), cyl(.075, .075, .04, 12, (0, y, .24), material=m)]


def bear_hide(): return hide(c("oso", .23, .12, .06, rough=.9), c("cuero_oso", .52, .33, .18), 1) + [sph(.15, 14, (0, -.05, .55), (1, .45, .9), c("oso", .23, .12, .06)), sph(.05, 10, (.11, -.05, .67), material=c("oso", .23, .12, .06)), sph(.05, 10, (-.11, -.05, .67), material=c("oso", .23, .12, .06))]
def leather():
    tan, edge, cord = c("cuero", .56, .29, .11), c("canto", .36, .17, .06), c("cordon", .80, .62, .36)
    return [cyl(.19, .19, .95, 24, (0, 0, -.02), (0, PI / 2, 0), tan), cyl(.13, .13, .97, 20, (0, 0, -.02), (0, PI / 2, 0), edge), cyl(.07, .07, .98, 16, (0, 0, -.02), (0, PI / 2, 0), tan), box((.93, .30, .05), (0, -.16, -.19), (.12, 0, 0), .015, tan)] + [torus(.197, .024, (x, 0, -.02), (0, PI / 2, 0), cord) for x in (-.24, .24)]
def claw(): return tube([(-.30, 0, .34), (-.10, 0, .30), (.10, 0, .16), (.22, 0, -.06), (.25, 0, -.32), (.22, 0, -.46)], [.17, .155, .125, .09, .045, .003], c("garra", .11, .09, .08, rough=.25), 16) + [sph(.19, 14, (-.36, 0, .34), (1, .9, 1), c("oso", .23, .12, .06))]
def meat():
    red, fat, bone = c("carne", .62, .10, .09, rough=.35), c("grasa", .93, .76, .66), c("hueso", .92, .87, .74)
    a = [(.42 * math.cos(t) * (1 + .12 * math.sin(2 * t)), .33 * math.sin(t) * (1 + .14 * math.cos(3 * t))) for t in [i * PI / 12 for i in range(24)]]
    return [slab(a, .20, fat, .1, .04), slab([(x * .86, z * .84) for x, z in a], .05, red, -.09), cyl(.085, .085, .28, 16, (-.12, -.02, .02), (PI / 2, 0, 0), bone), cyl(.045, .045, .30, 12, (-.12, -.02, .02), (PI / 2, 0, 0), red)] + [box((.20, .03, .025), (.15, -.145, z), (0, .5, 0), .01, fat) for z in (-.06, .06)]
def wool():
    rnd, w = random.Random(4), c("lana", .93, .90, .82, rough=1)
    return [sph(.26, 14, (0, 0, 0), (1.25, 1, 1), w)] + [sph(rnd.uniform(.10, .16), 10, (.36 * math.cos(a) * math.cos(b), .27 * math.sin(a) * math.cos(b), .28 * math.sin(b)), material=w) for a, b in [(rnd.uniform(0, 2 * PI), rnd.uniform(-1.1, 1.3)) for _ in range(46)]]
def flax():
    stem, blue, cord, rnd, out = c("tallo", .52, .56, .22), c("flor", .28, .42, .92), c("cordon", .80, .62, .36), random.Random(2), []
    for i in range(16):
        x = (i / 15 - .5)
        top = (x * .62, rnd.uniform(-.08, .08), .34 + rnd.uniform(-.06, .10))
        out += tube([(x * .42, rnd.uniform(-.06, .06), -.5), (x * .12, 0, -.08), top], [.014, .014, .010], stem, 6)
        out += [sph(.052, 8, top, (1, 1, .6), blue), sph(.018, 6, (top[0], top[1] - .04, top[2] + .02), material=c("centro", .98, .85, .3))]
    return out + [torus(.085, .028, (0, 0, -.08), (0, 0, 0), cord)]
def torch():
    wood, rag, f1, f2, f3 = c("palo", .34, .18, .08), c("trapo", .55, .43, .27), c("f1", 1, .28, .02, glow=1.6), c("f2", 1, .60, .05, glow=2), c("f3", 1, .92, .45, glow=2.4)
    return [cyl(.05, .065, .85, 12, (0, 0, -.30), material=wood), cyl(.09, .12, .24, 14, (0, 0, .16), material=rag)] + [torus(.105, .018, (0, 0, z), (.12, 0, 0), wood) for z in (.09, .22)] + [sph(.17, 16, (0, 0, .36), (1, 1, 1.1), f1), cyl(.155, 0, .40, 16, (0, 0, .60), material=f1), cyl(.07, 0, .26, 12, (.12, 0, .49), (0, .35, 0), f1), sph(.12, 14, (0, -.09, .33), (1, 1, 1.1), f2), cyl(.10, 0, .26, 14, (0, -.09, .49), material=f2), sph(.07, 12, (0, -.17, .30), (1, 1, 1.3), f3)]
def axe():
    wood, steel, edge = c("palo", .45, .25, .11), c("acero", .42, .46, .52, .9, .35), c("filo", .85, .89, .95, .9, .2)
    return [cyl(.045, .055, 1.15, 12, (0, 0, -.08), material=wood), slab([(-.12, .30), (.10, .32), (.36, .50), (.40, .30), (.36, .02), (.10, .16), (-.12, .18)], .10, steel, .05, .02), slab([(.33, .50), (.40, .54), (.46, .28), (.40, -.03), (.33, .02), (.38, .28)], .05, edge, .025, .01)]
def apple():
    red = c("manzana", .75, .06, .05, rough=.25)
    return [sph(.27, 20, (x, y, 0), (1, 1, 1.12), red) for x, y in ((.09, .06), (-.09, .06), (.0, -.09))] + tube([(0, 0, .22), (.02, 0, .34), (.07, 0, .44)], [.022, .018, .02], c("palo", .30, .16, .07)) + [slab([(.05, .34), (.16, .44), (.32, .44), (.22, .33)], .03, c("hoja", .20, .50, .12), 0, .01)]
def mushroom():
    cap, stem, dot = c("sombrero", .62, .17, .08, rough=.4), c("pie", .92, .85, .70), c("lunar", .97, .92, .80)
    out = [cyl(.13, .09, .42, 16, (0, 0, -.20), material=stem), sph(.38, 24, (0, 0, .02), (1, 1, .28), stem), sph(.40, 24, (0, 0, .08), (1, 1, .72), cap)]
    return out + [sph(r, 10, (x, y, z), (1, .5, 1), dot) for r, x, y, z in ((.075, -.10, -.33, .20), (.055, .16, -.32, .14), (.05, .02, -.24, .30), (.045, -.26, -.26, .10))]
def berries():
    leaf, b = c("hoja", .20, .50, .12), c("baya", .24, .10, .55, rough=.2)
    out = [slab([(0, .16), (s * .18, .36), (s * .46, .34), (s * .28, .16)], .03, leaf, .05, .01) for s in (1, -1)]
    return out + [sph(.17, 16, p, material=b) for p in ((-.18, 0, .04), (.18, 0, .04), (0, -.06, -.04), (-.10, 0, -.26), (.12, 0, -.25), (0, .05, .14))] + tube([(0, 0, .16), (.03, 0, .46)], [.02, .02], c("palo", .30, .16, .07))
def carrot():
    o, g = c("zanahoria", .95, .38, .05, rough=.45), c("hoja", .20, .50, .12)
    out = [cyl(.01, .17, .78, 18, (0, 0, -.16), material=o), sph(.17, 18, (0, 0, .23), (1, 1, .55), o)] + [torus(.03 + .165 * (z + .55) / .78, .008, (0, 0, z), material=c("raya", .75, .26, .03)) for z in (-.30, -.10, .06, .16)]
    return out + [p for a in (-.5, -.25, 0, .25, .5) for p in tube([(0, 0, .28), (a * .3, 0, .46), (a * .75, 0, .62)], [.025, .03, .012], g)]
def cabbage():
    a, b, rnd, out = c("repollo", .52, .72, .32), c("nervio", .78, .88, .58), random.Random(7), []
    out.append(sph(.32, 22, (0, 0, .03), material=b))
    for i in range(9):
        t = i * 2 * PI / 9
        o = sph(.27, 18, (.17 * math.cos(t), .17 * math.sin(t), -.05 + .03 * (i % 2)), (1, .30, 1.05), a if i % 2 else c("repollo2", .36, .60, .22))
        o.rotation_euler = (-.35, 0, t - PI / 2)
        out.append(o)
    return out
def potato():
    p, d, rnd = c("papa", .67, .47, .24, rough=.8), c("ojo", .42, .27, .12), random.Random(3)
    return [sph(.30, 20, (-.05, 0, 0), (1.35, 1, .95), p), sph(.22, 18, (.24, .02, .04), (1.1, 1, .95), p)] + [sph(.026, 8, (x, -.285 + abs(x) * .10, z), (1.4, .5, .7), d) for x, z in ((-.28, .05), (-.08, .09), (.06, -.07), (.25, .06), (-.16, -.11))]
def ring():
    br = c("laton", .85, .62, .22, .95, .25)
    return [torus(.32, .055, (0, 0, -.08), (PI / 2, 0, 0), br), cyl(.12, .15, .10, 8, (0, 0, .28), material=br), k.sph(.13, 8, (0, 0, .36), (1, 1, .75), c("gema", .10, .55, .75, .1, .1))]
def bracelet():
    cu = c("cobre", .80, .36, .18, .95, .3)
    return [torus(.36, .075, (0, 0, 0), (1.05, 0, 0), cu)] + [sph(.085, 14, (.36 * math.cos(t), .36 * math.sin(t) * math.cos(1.05), .36 * math.sin(t) * math.sin(1.05)), material=c("cobre2", .92, .55, .32, .95, .22)) for t in [i * PI / 4 for i in range(8)]]
def stone(): return [sph(.36, 28, (0, 0, 0), (1.2, 1, .72), c("pulida", .25, .45, .48, .1, .12)), torus(.31, .012, (0, 0, .13), (0, .08, 0), c("veta", .75, .85, .82, rough=.2))]
def feather():
    w, q = c("pluma", .86, .88, .93), c("canon", .55, .46, .36)
    side = [(.02, -.30), (.14, -.20), (.20, 0), (.19, .24), (.10, .46), (0, .60)]
    return [slab(side + [(-.02, .5), (-.02, -.30)], .02, w, 0, .004), slab([(-x * .75, z - .03) for x, z in side] + [(.02, .5), (.02, -.30)], .02, c("pluma2", .62, .67, .78), .005, .004)] + tube([(.0, -.01, .56), (0, -.02, 0), (.0, -.02, -.34), (-.04, 0, -.62)], [.006, .014, .018, .012], q)
def antler():
    m = c("asta", .72, .56, .36, rough=.55)
    out = tube([(-.10, 0, -.52), (-.02, 0, -.25), (-.10, 0, .05), (-.02, 0, .32), (.14, 0, .56)], [.075, .065, .055, .04, .006], m)
    for a, b, e in (((-.03, 0, -.24), (.18, 0, -.14), (.28, 0, .06)), ((-.10, 0, .04), (-.30, 0, .14), (-.36, 0, .36)), ((-.03, 0, .30), (.0, 0, .30), (.32, 0, .28))):
        out += tube([a, b, e], [.05, .035, .005], m)
    return out + [torus(.08, .03, (-.10, 0, -.47), (0, .25, 0), m)]
def shard():
    m = c("fragmento", .55, .80, 1, .2, .1, .35)
    a = cyl(.17, 0, .42, 6, (0, 0, .30), material=m); b = cyl(.02, .17, .52, 6, (0, 0, -.17), material=m)
    return [a, b, cyl(.07, 0, .24, 5, (.24, 0, -.10), (0, .4, 0), m), cyl(.05, 0, .18, 5, (-.22, 0, .10), (0, -.4, 0), m)]


ITEMS = {
    "piel_oso": (bear_hide, 0), "garra_oso": (claw, 0), "carne_oso": (meat, .15), "cuero": (leather, .35), "lana": (wool, 0), "lino": (flax, 0),
    "libro_herrero": (lambda: book(c("tapa_h", .42, .09, .07), e_hammer), .35), "libro_curtidor": (lambda: book(c("tapa_c", .36, .19, .08), e_knife), .35),
    "libro_sastre": (lambda: book(c("tapa_s", .33, .12, .45), e_needle), .35), "libro_alquimista": (lambda: book(c("tapa_a", .07, .33, .24), e_flask), .35),
    "antorcha": (torch, 0), "hacha_lenador": (axe, 0), "manzana": (apple, .3), "hongo": (mushroom, 0), "baya": (berries, 0), "zanahoria": (carrot, 0),
    "repollo": (cabbage, .3), "papa": (potato, .2), "anillo_laton": (ring, .5), "pulsera_cobre": (bracelet, 0), "piedra_pulida": (stone, .3), "pluma": (feather, 0),
    "asta": (antler, 0), "fragmento_nucleo": (shard, .3),
}
ROLL = {"antorcha": .5, "hacha_lenador": .45, "zanahoria": -2.4, "pluma": .6, "lino": .15, "fragmento_nucleo": .25}


def main():
    argv = sys.argv[sys.argv.index("--") + 1:]
    out, only = argv[0], set(argv[1:])
    os.makedirs(out, exist_ok=True)
    for name, (make, turn) in ITEMS.items():
        if only and name not in only:
            continue
        k.clear_scene()
        cam = k.setup_render()
        bpy.context.scene.cycles.samples = 48
        parts = make()
        bpy.context.view_layer.update()
        o = k.join_parts(name, parts)
        o.rotation_euler = (0, ROLL.get(name, 0), turn)
        bpy.context.view_layer.update()
        d = Vector((0, -1, .32)).normalized()
        rot = d.to_track_quat("Z", "Y")
        right, up = rot @ Vector((1, 0, 0)), rot @ Vector((0, 1, 0))
        pts = [o.matrix_world @ v.co for v in o.data.vertices]
        xs, ys = [p.dot(right) for p in pts], [p.dot(up) for p in pts]
        cam.data.ortho_scale = max(max(xs) - min(xs), max(ys) - min(ys)) / .86
        cam.location = right * (max(xs) + min(xs)) / 2 + up * (max(ys) + min(ys)) / 2 + d * 6
        cam.rotation_euler = rot.to_euler()
        bpy.context.scene.render.filepath = os.path.join(out, name + ".png")
        bpy.ops.render.render(write_still=True)
        print("ICONO", name)


main()
