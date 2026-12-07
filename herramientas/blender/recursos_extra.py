"""Items that had no model yet: crafted goods, monster drops and potion variants.

Same style as the other recurso scripts (one bmesh per model, palette
materials, metres, base at z = 0). Rarity is NOT decided here: it lives in
Narrativa.json. The palette entries below are added to comun.PALETTE on import.
"""
import math
import random

import bmesh
from mathutils import Matrix, Vector

import comun
from comun import (Model, box, displace, double_side, faceted_rock, lathe, loft,
                   mark_by_noise, move, rot, sweep, torus, uv_sphere)
from recursos_monstruo import leaf

FOLDER = "Recursos"

comun.PALETTE.update({
    "trigo_dorado": ((0.88, 0.70, 0.27), 0.75, 0.0, 1.0),
    "papel": ((0.93, 0.87, 0.71), 0.90, 0.0, 1.0),
    "tapa_libro": ((0.50, 0.14, 0.12), 0.65, 0.0, 1.0),
    "tela_roja": ((0.62, 0.16, 0.14), 0.90, 0.0, 1.0),
    "pocion_azul": ((0.16, 0.36, 0.92), 0.10, 0.0, 0.92),
    "pocion_verde": ((0.20, 0.80, 0.30), 0.10, 0.0, 0.92),
    "pocion_amarilla": ((0.88, 0.80, 0.20), 0.10, 0.0, 0.92),
    "sombra": ((0.26, 0.10, 0.46), 0.15, 0.0, 0.95),
    "violeta_brillo": ((0.68, 0.34, 0.98), 0.30, 0.0, 1.0),
    "chispa": ((1.00, 0.93, 0.45), 0.30, 0.0, 1.0),
    "verde_goblin": ((0.46, 0.62, 0.28), 0.75, 0.0, 1.0),
    "carne_rosa": ((0.82, 0.48, 0.44), 0.70, 0.0, 1.0),
    "hongo": ((0.58, 0.38, 0.22), 0.85, 0.0, 1.0),
    "esporas_polvo": ((0.72, 0.60, 0.30), 0.95, 0.0, 1.0),
    "escama_verde": ((0.24, 0.52, 0.38), 0.35, 0.2, 1.0),
    "escama_borde": ((0.13, 0.30, 0.26), 0.45, 0.2, 1.0),
    "escama_roja": ((0.68, 0.18, 0.14), 0.35, 0.2, 1.0),
    "escama_roja_borde": ((0.90, 0.58, 0.20), 0.40, 0.4, 1.0),
    "seda": ((0.74, 0.79, 0.90), 0.45, 0.0, 1.0),
    "rubi": ((0.90, 0.12, 0.16), 0.25, 0.0, 1.0),
    "acero_maldito": ((0.24, 0.13, 0.38), 0.30, 0.9, 1.0),
    "oxido": ((0.50, 0.28, 0.15), 0.90, 0.2, 1.0),
    "cuerno_negro": ((0.16, 0.06, 0.08), 0.35, 0.0, 1.0),
    "brasa": ((1.00, 0.38, 0.10), 0.40, 0.0, 1.0),
    "membrana": ((0.36, 0.26, 0.36), 0.80, 0.0, 1.0),
    "luna_petalo": ((0.82, 0.88, 1.00), 0.60, 0.0, 1.0),
    "velo": ((0.45, 0.72, 0.92), 0.40, 0.0, 0.85),
    "garra": ((0.30, 0.29, 0.22), 0.55, 0.0, 1.0),
    "piel_necro": ((0.42, 0.50, 0.44), 0.80, 0.0, 1.0),
    "tierra_humeda": ((0.25, 0.18, 0.12), 0.95, 0.0, 1.0),
    "lombriz": ((0.80, 0.47, 0.47), 0.45, 0.0, 1.0),
    "hilo_verde": ((0.20, 0.38, 0.22), 0.80, 0.0, 1.0),
})

ROUND_FLASK = [(0, 0), (0.028, 0.002), (0.052, 0.022), (0.06, 0.05), (0.057, 0.075),
               (0.046, 0.097), (0.024, 0.113), (0.019, 0.125), (0.019, 0.15),
               (0.024, 0.153), (0.024, 0.158), (0.016, 0.158), (0, 0.158)]
ROUND_CORK = [(0.0145, 0.15), (0.0165, 0.175), (0.0185, 0.185), (0.0165, 0.19), (0, 0.19)]
VIAL = [(0, 0), (0.022, 0.001), (0.028, 0.01), (0.028, 0.085), (0.022, 0.095),
        (0.012, 0.108), (0.011, 0.14), (0.015, 0.143), (0.015, 0.148), (0.009, 0.148),
        (0, 0.148)]
VIAL_CORK = [(0.0105, 0.14), (0.0125, 0.16), (0.014, 0.168), (0.012, 0.173), (0, 0.173)]


def _flask(name, fluid, vial=False, sparks=None, collar=False):
    """Glass flask whose lower part is the outer 'fluid' surface (reads even if
    the glass is opaque), cork, string; optional floating sparks above it."""
    m = Model(name)
    prof, cork = (VIAL, VIAL_CORK) if vial else (ROUND_FLASK, ROUND_CORK)
    fill = 4 if vial else 4
    spans = [fluid] * fill + ["vidrio"] * (len(prof) - 1 - fill)
    m.add(lathe(m, prof, 16, "vidrio", span_mats=spans))
    m.add(lathe(m, cork, 10, "corcho"))
    neck_z, neck_r = (0.12, 0.0135) if vial else (0.135, 0.0205)
    m.add(torus(m, neck_r, 0.0025, center=(0, 0, neck_z), segs=12, sides=4,
                mat="plata" if collar else "cuerda"))
    for k, (x, y, z, r) in enumerate(sparks or []):
        m.add(uv_sphere(m, r, "violeta_brillo" if fluid == "sombra" else "chispa", segs=8, rings=6),
              matrix=move(x, y, z + 0.19))
    return m.finish(35)


def pocion_mana():
    """Blue potion flask (mana)."""
    return _flask("pocion_mana", "pocion_azul")


def pocion_vigor():
    """Green potion flask (vigor)."""
    return _flask("pocion_vigor", "pocion_verde")


def antidoto():
    """Slim vial of yellow-green antidote with a white cross label."""
    m = Model("antidoto")
    m.add(lathe(m, VIAL, 16, "vidrio", span_mats=["pocion_amarilla"] * 4 + ["vidrio"] * 6))
    m.add(lathe(m, VIAL_CORK, 10, "corcho"))
    m.add(box(m, (0.012, 0.004, 0.036), center=(0, -0.0285, 0.05), mat="tela_lino"))
    m.add(box(m, (0.036, 0.004, 0.012), center=(0, -0.0285, 0.05), mat="tela_lino"))
    return m.finish(35)


def frasco_chispa():
    """Flask of will-o'-the-wisp spark: pale glowing liquid, sparks over the cork."""
    return _flask("chispa_fatua", "chispa", sparks=[(0, 0, 0.0, 0.011), (0.03, 0.01, 0.03, 0.007),
                                                    (-0.025, -0.015, 0.045, 0.006)])


def frasco_sombra():
    """Flask of shadow essence: dark violet liquid, silver collar, violet wisps."""
    return _flask("esencia_sombra", "sombra", collar=True,
                  sparks=[(0, 0, 0.0, 0.010), (-0.03, 0.01, 0.035, 0.007), (0.025, -0.012, 0.05, 0.006)])


def trigo():
    """Standing sheaf of wheat tied with string, golden ears fanning out on top."""
    m = Model("trigo")
    r = random.Random(131)
    tie_z, n = 0.13, 11
    for i in range(n):
        a = 2 * math.pi * i / n + r.uniform(-0.15, 0.15)
        d = Vector((math.cos(a), math.sin(a), 0))
        h = r.uniform(0.28, 0.33)
        pts = [d * 0.05, d * 0.022 + Vector((0, 0, tie_z)), d * 0.05 + Vector((0, 0, tie_z + 0.08)),
               d * 0.085 + Vector((0, 0, h - 0.04)) + Vector((0, 0, 0.04))]
        pts[0].z = 0.0
        m.add(sweep(m, pts, [0.0035, 0.0035, 0.003, 0.0025], 5, "tallo"))
        tip = pts[3]
        up = (tip - pts[2]).normalized()
        ear = uv_sphere(m, 0.5, "trigo_dorado", segs=8, rings=6)
        ear.transform(Matrix.Diagonal((0.012, 0.012, 0.05, 1)))
        ear.transform(up.to_track_quat("Z", "Y").to_matrix().to_4x4())
        m.add(ear, matrix=move(*(tip + up * 0.02)))
        for k in range(3):  # awns
            aw = sweep(m, [tip + up * (0.04 + 0.006 * k), tip + up * (0.075 + 0.006 * k) + d * 0.01],
                       [0.0012, 0.0006], 4, "trigo_dorado")
            m.add(aw)
    m.add(torus(m, 0.027, 0.0045, center=(0, 0, tie_z), segs=14, sides=5, mat="cuerda"))
    return m.finish(40)


def _ingot(name, mat, mark_mat, wear=0.0, seed=0):
    """Trapezoid ingot like lingote_hierro; `wear` adds dents and rust patches."""
    m = Model(name)
    bm = bmesh.new()
    bx, by, tx, ty, h = 0.1, 0.045, 0.082, 0.032, 0.05
    vs = [bm.verts.new(p) for p in (
        (-bx, -by, 0), (bx, -by, 0), (bx, by, 0), (-bx, by, 0),
        (-tx, -ty, h), (tx, -ty, h), (tx, ty, h), (-tx, ty, h))]
    for f in ((0, 3, 2, 1), (4, 5, 6, 7), (0, 1, 5, 4), (1, 2, 6, 5), (2, 3, 7, 6), (3, 0, 4, 7)):
        bm.faces.new([vs[i] for i in f])
    bmesh.ops.bevel(bm, geom=list(bm.edges), offset=0.005, segments=2, affect="EDGES",
                    clamp_overlap=True, profile=0.5)
    bm.normal_update()
    top = max(bm.faces, key=lambda f: f.calc_center_median().z * (f.normal.z > 0.99))
    bmesh.ops.inset_region(bm, faces=[top], thickness=0.02, depth=0)
    bmesh.ops.inset_region(bm, faces=[top], thickness=0.004, depth=-0.003)
    for f in bm.faces:
        f.material_index = m.mi(mat)
    top.material_index = m.mi(mark_mat)
    if wear:
        bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=2, use_grid_fill=True)
        displace(bm, wear, 25, seed)
        mark_by_noise(m, bm, "oxido", 30, 0.12, seed)
    m.add(bm)
    return m.finish(35)


def lingote_cobre():
    """Copper ingot."""
    return _ingot("lingote_cobre", "cobre", "cobre")


def lingote_viejo():
    """Old dented iron ingot, dark, with rust patches."""
    return _ingot("lingote_viejo", "hierro_oscuro", "oxido", wear=0.0035, seed=141)


def acero_maldito():
    """Cursed steel ingot: purple-black metal with a glowing violet rune plate."""
    return _ingot("acero_maldito", "acero_maldito", "violeta_brillo")


def cantimplora():
    """Empty leather-covered canteen, open: dark mouth, no cork."""
    return _canteen("cantimplora", False)


def cantimplora_llena():
    """Full canteen: corked, with a drop of water beside it."""
    return _canteen("cantimplora_llena", True)


def _canteen(name, full):
    m = Model(name)
    prof = [(0, 0), (0.05, 0), (0.07, 0.02), (0.075, 0.06), (0.07, 0.1), (0.05, 0.13),
            (0.03, 0.145), (0.022, 0.16), (0.022, 0.175), (0, 0.175)]
    body = lathe(m, prof, 18, "cuero")
    body.transform(Matrix.Diagonal((1, 0.55, 1, 1)))
    m.add(body)
    m.add(lathe(m, [(0.027, 0.168), (0.027, 0.19), (0.021, 0.19), (0.021, 0.168), (0.027, 0.168)],
                12, "hierro_oscuro", cap_bottom=False, cap_top=False))
    if full:
        m.add(lathe(m, [(0.017, 0.185), (0.02, 0.2), (0.022, 0.21), (0, 0.21)], 10, "corcho"))
        drop = lathe(m, [(0, 0), (0.018, 0.004), (0.025, 0.016), (0.02, 0.03),
                         (0.01, 0.046), (0.003, 0.058), (0, 0.062)], 12, "agua")
        m.add(drop, matrix=move(0.1, -0.05, 0))
    else:
        m.add(lathe(m, [(0.021, 0.172), (0.021, 0.188), (0, 0.188)], 12, "roca_oscura"))
    strap = sweep(m, [(-0.072, 0, 0.1), (-0.05, 0, 0.19), (0, 0, 0.235), (0.05, 0, 0.19), (0.072, 0, 0.1)],
                  [0.006] * 5, 6, "cuero_claro", flatten=0.5)
    m.add(strap)
    return m.finish(40)


def libro_cocinero():
    """Red cookbook lying flat: gold ring with a crossed spoon and knife, ribbon."""
    m = Model("libro_cocinero")
    W, L = 0.2, 0.27
    m.add(box(m, (W, L, 0.008), center=(0, 0, 0.004), mat="tapa_libro", bevel=0.002))
    m.add(box(m, (W, L, 0.008), center=(0, 0, 0.046), mat="tapa_libro", bevel=0.002))
    m.add(box(m, (0.012, L, 0.05), center=(-W / 2 + 0.006, 0, 0.025), mat="tapa_libro", bevel=0.003))
    m.add(box(m, (W - 0.022, L - 0.014, 0.036), center=(0.002, 0, 0.025), mat="papel"))
    m.add(torus(m, 0.05, 0.0035, center=(0.006, 0, 0.0505), segs=20, sides=5, mat="oro"))
    m.add(box(m, (0.085, 0.009, 0.003), center=(0.006, 0, 0.0515), mat="oro", rot_z=math.radians(40)))
    m.add(box(m, (0.085, 0.009, 0.003), center=(0.006, 0, 0.0515), mat="oro", rot_z=math.radians(-40)))
    m.add(box(m, (0.012, 0.07, 0.002), center=(0.07, -L / 2 - 0.025, 0.003), mat="tela_roja"))
    return m.finish(40)


def mochila_grande():
    """Large leather backpack: flap, front pocket, straps with buckles, bedroll."""
    m = Model("mochila_grande")
    m.add(box(m, (0.3, 0.2, 0.34), center=(0, 0, 0.17), mat="cuero", bevel=0.04, segs=3))
    m.add(box(m, (0.31, 0.21, 0.1), center=(0, 0, 0.32), mat="cuero_claro", bevel=0.03, segs=3))
    m.add(box(m, (0.22, 0.07, 0.15), center=(0, -0.13, 0.1), mat="cuero_claro", bevel=0.02, segs=2))
    for sx in (-0.07, 0.07):
        m.add(box(m, (0.03, 0.012, 0.3), center=(sx, -0.108, 0.2), mat="cuero_claro", bevel=0.003))
        m.add(box(m, (0.04, 0.012, 0.03), center=(sx, -0.118, 0.3), mat="oro", bevel=0.003))
    m.add(sweep(m, [(-0.18, 0, 0.42), (0.18, 0, 0.42)], [0.05, 0.05], 12, "tela_saco"))
    for x in (-0.1, 0.1):
        m.add(torus(m, 0.052, 0.005, center=(x, 0, 0.42), segs=14, sides=5, mat="cuerda"),
              matrix=move(x, 0, 0.42) @ rot("Y", 90) @ move(-x, 0, -0.42))
    return m.finish(40)


def oreja_goblin():
    """Severed pointed goblin ear, green, with a pink cut base and a small hoop."""
    m = Model("oreja_goblin")
    pts = [(0, 0, 0.012), (0.018, 0, 0.05), (0.05, 0, 0.088), (0.1, 0, 0.1)]
    m.add(sweep(m, pts, [0.03, 0.034, 0.02, 0.004], 8, "verde_goblin", cap=False, flatten=0.22))
    m.add(lathe(m, [(0, 0.0), (0.028, 0.0), (0.03, 0.012), (0, 0.012)], 10, "carne_rosa"))
    m.add(torus(m, 0.012, 0.0028, center=(0.012, 0.0, 0.05), segs=12, sides=5, mat="oro"),
          matrix=move(0.02, 0, 0.0) @ rot("X", 90))
    return m.finish(40)


def esporas():
    """Cloth pouch tied with string, brown spore dust spilling, one small mushroom."""
    m = Model("esporas")
    prof = [(0, 0), (0.035, 0.002), (0.056, 0.02), (0.06, 0.045), (0.048, 0.07),
            (0.025, 0.088), (0.014, 0.096), (0.024, 0.108), (0.03, 0.125), (0.02, 0.122), (0, 0.118)]
    m.add(lathe(m, prof, 14, "cuero_claro"))
    m.add(torus(m, 0.016, 0.0035, center=(0, 0, 0.098), segs=12, sides=4, mat="cuerda"))
    r = random.Random(151)
    for _ in range(9):
        a = r.uniform(0, 6.28)
        d = r.uniform(0.05, 0.1)
        m.add(uv_sphere(m, r.uniform(0.01, 0.017), "esporas_polvo", segs=8, rings=5),
              matrix=move(math.cos(a) * d, math.sin(a) * d - 0.01, 0.006) @ Matrix.Diagonal((1, 1, 0.55, 1)))
    stem = lathe(m, [(0.007, 0), (0.0085, 0.02), (0.006, 0.04), (0, 0.04)], 8, "tela_lino")
    m.add(stem, matrix=move(0.075, -0.045, 0))
    cap = lathe(m, [(0.03, 0.0), (0.028, 0.012), (0.018, 0.022), (0, 0.027)], 10, "hongo")
    m.add(cap, matrix=move(0.075, -0.045, 0.034))
    return m.finish(40)


def insignia_clan():
    """Round clan badge: dark iron disc, gold rim, crossed swords, cord loop. Leaning."""
    m = Model("insignia_clan")
    T = rot("X", -55)
    m.add(lathe(m, [(0, 0), (0.06, 0), (0.06, 0.008), (0, 0.008)], 24, "hierro_oscuro"), matrix=T)
    m.add(torus(m, 0.06, 0.0065, center=(0, 0, 0.005), segs=24, sides=6, mat="oro"), matrix=T)
    for ang in (45, -45):
        m.add(box(m, (0.1, 0.009, 0.004), center=(0, 0, 0.0105), mat="plata", rot_z=math.radians(ang)), matrix=T)
    m.add(lathe(m, [(0, 0.008), (0.012, 0.008), (0.012, 0.014), (0, 0.016)], 10, "oro"), matrix=T)
    m.add(torus(m, 0.013, 0.0035, center=(0, 0.07, 0.004), segs=12, sides=5, mat="cuerda"), matrix=T)
    return m.finish(40)


def seda_arana():
    """Skein of spider silk: a hank of loops tied with a band."""
    m = Model("seda_arana")
    for k in range(6):
        t = torus(m, 0.07 + 0.002 * (k % 3), 0.007, segs=24, sides=5, mat="seda", sy=0.55)
        m.add(t, matrix=rot("Z", k * 30) @ rot("X", 90 + (k - 3) * 4) @ move(0, 0, 0))
    m.add(box(m, (0.02, 0.015, 0.07), center=(0.07, 0, 0.0), mat="cuerda", bevel=0.004))
    return m.finish(40)


def _scale(name, r, h, body, rim, seed):
    """Ridged fan-shaped scale lying on its back, pointed on one side."""
    m = Model(name)
    prof = [(r, 0), (0.93 * r, 0.3 * h), (0.76 * r, 0.62 * h), (0.56 * r, 0.85 * h),
            (0.3 * r, 0.98 * h), (0, h)]
    spans = [rim, body, rim, body, rim]

    def rf(i, a):
        c = math.cos(a)
        return 1 + 0.45 * max(0.0, c) ** 3 - 0.1 * max(0.0, -c)

    bm = lathe(m, prof, 24, body, rfunc=rf, span_mats=spans)
    bm.transform(Matrix.Diagonal((1, 0.8, 1, 1)))
    displace(bm, 0.0008, 40, seed)
    m.add(bm, matrix=rot("Y", -22))
    return m.finish(40)


def escama_pantano():
    """Teal swamp-lizard scale."""
    return _scale("escama_pantano", 0.06, 0.016, "escama_verde", "escama_borde", 161)


def escama_guiverno():
    """Big crimson wyvern scale with a golden edge."""
    return _scale("escama_guiverno", 0.085, 0.022, "escama_roja", "escama_roja_borde", 162)


def mercancia_robada():
    """Red cloth bundle tied with rope, a gold coin pair and a gem poking out."""
    m = Model("mercancia_robada")
    m.add(box(m, (0.24, 0.17, 0.12), center=(0, 0, 0.06), mat="tela_roja", bevel=0.04, segs=3))
    for x in (-0.05, 0.05):
        m.add(box(m, (0.018, 0.176, 0.126), center=(x, 0, 0.06), mat="cuerda", bevel=0.005))
    m.add(box(m, (0.246, 0.018, 0.126), center=(0, 0, 0.06), mat="cuerda", bevel=0.005))
    m.add(lathe(m, [(0, 0), (0.025, 0), (0.025, 0.005), (0, 0.005)], 14, "oro"),
          matrix=move(0.02, 0.0, 0.118) @ rot("Y", 25))
    m.add(lathe(m, [(0, 0), (0.025, 0), (0.025, 0.005), (0, 0.005)], 14, "oro"),
          matrix=move(-0.03, 0.02, 0.114) @ rot("X", -20))
    m.add(uv_sphere(m, 0.016, "rubi", segs=6, rings=4), matrix=move(0.0, -0.04, 0.125))
    return m.finish(40)


def esquirla_gargola():
    """Cluster of jagged grey gargoyle-stone shards."""
    m = Model("esquirla_gargola")
    r = random.Random(171)
    for i, (x, y, h, w, tilt) in enumerate([(0, 0, 0.17, 0.04, 8), (0.05, 0.03, 0.1, 0.03, -22),
                                              (-0.045, 0.02, 0.085, 0.028, 25), (0.01, -0.05, 0.06, 0.025, 40)]):
        prof = [(w, 0), (w * 1.05, 0.35 * h), (w * 0.8, 0.7 * h), (w * 0.3, 0.93 * h), (0, h)]
        shard = lathe(m, prof, 5, "roca_oscura", span_mats=["roca_oscura", "piedra", "roca_oscura", "piedra"],
                      rfunc=lambda i_, a: 1 + 0.25 * math.sin(a * 2 + i_))
        displace(shard, 0.002, 30, 172 + i)
        m.add(shard, matrix=move(x, y, 0.0) @ rot("Y", tilt) @ rot("Z", r.uniform(0, 90)))
    return m.finish(60)


def corazon_piedra():
    """Stone heart cracked and glowing red in the fissures."""
    m = Model("corazon_piedra")
    for sx in (-1, 1):
        lobe = uv_sphere(m, 0.052, "roca_oscura", segs=16, rings=10)
        displace(lobe, 0.004, 25, 181 + sx)
        mark_by_noise(m, lobe, "rubi", 22, 0.33, 183 + sx)
        m.add(lobe, matrix=move(sx * 0.036, 0, 0.088) @ Matrix.Diagonal((1, 0.85, 1.0, 1)))
    cone = lathe(m, [(0, 0), (0.014, 0.01), (0.042, 0.035), (0.07, 0.068), (0.072, 0.09), (0, 0.108)],
                 16, "roca_oscura")
    cone.transform(Matrix.Diagonal((1, 0.85, 1, 1)))
    displace(cone, 0.003, 25, 185)
    mark_by_noise(m, cone, "rubi", 22, 0.35, 186)
    m.add(cone, matrix=move(0, 0, 0.004))
    return m.finish(40)


def cuerno_demonio():
    """Ridged black demon horn with a glowing ember tip and a gold band at the root."""
    m = Model("cuerno_demonio")
    n, T = 16, math.radians(95)
    R = 0.3 / T
    pts, radii = [], []
    for i in range(n):
        t = i / (n - 1)
        a = T * t
        pts.append((R * (1 - math.cos(a)), 0, R * math.sin(a)))
        radii.append((0.036 * (1 - t) ** 0.8 + 0.002) * (1 + 0.07 * math.cos(t * 12 * math.pi)))
    m.add(sweep(m, pts[:12], radii[:12], 10, "cuerno_negro", cap=True))
    m.add(sweep(m, pts[11:], radii[11:], 10, "brasa", cap=True))
    m.add(torus(m, 0.039, 0.005, center=(0, 0, 0.014), segs=16, sides=5, mat="oro"))
    return m.finish(40)


def ala_murcielago():
    """Bat wing: membrane with scalloped edge stretched over four finger bones."""
    m = Model("ala_murcielago")
    W = Vector((0, 0, 0.045))
    S = Vector((-0.1, -0.03, 0.03))
    angs, lens = (5, 40, 75, 110), (0.2, 0.24, 0.21, 0.15)
    tips = [Vector((L * math.cos(math.radians(a)), L * math.sin(math.radians(a)), 0.012))
            for a, L in zip(angs, lens)]
    bm = bmesh.new()
    vW, vS = bm.verts.new(W), bm.verts.new(S)
    vt = [bm.verts.new(t) for t in tips]
    faces = []
    for i in range(3):
        mid = (tips[i] + tips[i + 1]) / 2 * 0.62
        mid.z = 0.008
        vm = bm.verts.new(mid)
        faces += [(vW, vt[i], vm), (vW, vm, vt[i + 1])]
    faces.append((vW, vt[3], vS))
    for f in faces:
        bm.faces.new(f).material_index = m.mi("membrana")
    bm.normal_update()
    for f in bm.faces:
        if f.normal.z < 0:
            f.normal_flip()
    bm.normal_update()
    m.add(double_side(bm, 0.002), flat=True)
    for t in tips:
        m.add(sweep(m, [W, W.lerp(t, 0.5) + Vector((0, 0, 0.006)), t], [0.0045, 0.003, 0.0015], 6, "madera_oscura"))
    m.add(sweep(m, [S, S.lerp(W, 0.5) + Vector((0, 0, 0.012)), W], [0.006, 0.005, 0.0045], 6, "madera_oscura"))
    m.add(sweep(m, [W, W + Vector((-0.012, 0.02, 0.025)), W + Vector((-0.004, 0.035, 0.02))],
                [0.004, 0.003, 0.0012], 6, "hueso"))
    return m.finish(40)


def flor_lunar():
    """Moon flower: pale blue petals around a glowing centre on a leafy stem."""
    m = Model("flor_lunar")
    m.add(sweep(m, [(0, 0, 0), (0.008, 0, 0.07), (0, 0, 0.15)], [0.006, 0.005, 0.0045], 6, "tallo"))
    for k, a in enumerate((20, 200)):
        d = Vector((math.cos(math.radians(a)), math.sin(math.radians(a)), 0.35))
        m.add(leaf(m, Vector((0, 0, 0.018 + 0.03 * k)), d, 0.09, 0.03, "hoja_verde", droop=0.02))
    for i in range(8):
        a = math.radians(i * 45)
        d = Vector((math.cos(a), math.sin(a), 0.55))
        m.add(leaf(m, Vector((0, 0, 0.15)), d, 0.075, 0.03, "luna_petalo", droop=0.01, fold=0.1))
    m.add(uv_sphere(m, 0.014, "chispa", segs=10, rings=6), matrix=move(0, 0, 0.158))
    return m.finish(40)


def velo_espectral():
    """Torn ghostly veil: translucent cloth with a ragged hem, hung from a cord."""
    m = Model("velo_espectral")
    nu, nv, Wd, H = 14, 9, 0.2, 0.3
    bm = bmesh.new()
    rows = []
    for j in range(nv):
        v = j / (nv - 1)
        row = []
        for i in range(nu):
            u = i / (nu - 1) - 0.5
            bottom = 0.03 + 0.09 * (0.5 + 0.5 * math.sin(i * 1.9 + 0.7)) * (0.6 + 0.4 * math.cos(i * 0.8))
            z = H - (H - bottom) * v
            x = u * Wd * (1 + 0.3 * v)
            y = 0.028 * math.sin(i * 0.8 + v * 3.0) * v + 0.008 * math.sin(v * 6)
            row.append(bm.verts.new((x, y, z)))
        rows.append(row)
    for j in range(nv - 1):
        for i in range(nu - 1):
            bm.faces.new((rows[j][i], rows[j][i + 1], rows[j + 1][i + 1], rows[j + 1][i])).material_index = m.mi("velo")
    m.add(double_side(bm, 0.002))
    m.add(box(m, (Wd + 0.03, 0.012, 0.012), center=(0, 0, H + 0.004), mat="cuerda", bevel=0.003))
    return m.finish(60)


def garra_necrofago():
    """Long curved ghoul claw, yellowed, on a leathery grey-green knuckle."""
    m = Model("garra_necrofago")
    n, T, L, base_r, flat = 12, math.radians(75), 0.17, 0.02, 0.6
    R = L / T
    pts, radii = [], []
    for i in range(n):
        t = i / (n - 1)
        a = T * t
        rad = base_r * (1 - t) ** 0.8 + 0.0012
        pts.append((R * math.sin(a), R * (1 - math.cos(a)), rad * flat))
        radii.append(rad)
    m.add(sweep(m, pts, radii, 8, "garra", flatten=flat))
    knuckle = uv_sphere(m, 0.026, "piel_necro", segs=10, rings=7)
    displace(knuckle, 0.003, 40, 191)
    m.add(knuckle, matrix=move(-0.012, 0, 0.012) @ Matrix.Diagonal((1.1, 1, 0.8, 1)))
    m.add(torus(m, 0.021, 0.004, center=(0.008, 0, 0.012), segs=12, sides=5, mat="cuero"),
          matrix=move(0.008, 0, 0.012) @ rot("Y", 90) @ move(-0.008, 0, -0.012))
    return m.finish(40)


# ---------------------------------------------------------------- fishing (2026-12-07)

ROD_LENGTH = 1.6  # metres; the game holds it by the grip (FishingTuning.RodLength)


def cana_pescar():
    """Fishing rod standing on its butt: wooden knob, cork grip with a reel below, a tapering wooden pole wrapped in
    green thread at the line guides, iron guide rings and tip ring. Built along +Z, butt at the origin."""
    m = Model("cana_pescar")
    L = ROD_LENGTH
    m.add(lathe(m, [(0, 0), (0.016, 0.002), (0.02, 0.012), (0.019, 0.03), (0.017, 0.036), (0.017, 0.04)],
                16, "madera_oscura", cap_top=False))
    grip = [(0.017, 0.04), (0.019, 0.07), (0.0195, 0.13), (0.018, 0.2), (0.0165, 0.29), (0.015, 0.3)]
    m.add(lathe(m, grip, 16, "corcho", cap_bottom=False, cap_top=False))
    for z in (0.1, 0.16, 0.22):  # darker cork rings
        m.add(lathe(m, [(0.0198, z - 0.003), (0.0198, z + 0.003)], 16, "madera_oscura", cap_bottom=False, cap_top=False))
    m.add(lathe(m, [(0.016, 0.3), (0.016, 0.34), (0.013, 0.35)], 16, "hierro_oscuro", cap_bottom=False, cap_top=False))
    # The pole: one tapering lathe from the ferrule to the tip.
    steps = 14
    pole = [(0.0115 + (0.0028 - 0.0115) * (k / steps) ** 0.8, 0.35 + (L - 0.35) * k / steps) for k in range(steps + 1)]
    m.add(lathe(m, pole + [(0, L)], 10, "madera_media", cap_bottom=True, cap_top=False))
    # Reel under the grip: a spool on a short foot, a crank on its side.
    reel_z, reel_y = 0.255, -0.05
    m.add(box(m, (0.012, 0.03, 0.05), center=(0, -0.03, reel_z), mat="hierro_oscuro", bevel=0.002))
    spool = lathe(m, [(0, -0.012), (0.03, -0.012), (0.03, -0.008), (0.016, -0.006), (0.016, 0.006),
                      (0.03, 0.008), (0.03, 0.012), (0, 0.012)], 18, "hierro")
    m.add(spool, matrix=move(0, reel_y, reel_z) @ rot("Y", 90))
    m.add(lathe(m, [(0.0165, -0.006), (0.0165, 0.006)], 18, "cuerda", cap_bottom=False, cap_top=False),
          matrix=move(0, reel_y, reel_z) @ rot("Y", 90))  # line wound on the spool
    m.add(box(m, (0.004, 0.006, 0.036), center=(0.015, reel_y, reel_z - 0.012), mat="hierro_oscuro"))
    m.add(lathe(m, [(0.006, -0.007), (0.0065, 0.0), (0.005, 0.009), (0, 0.009)], 8, "madera_oscura"),
          matrix=move(0.015, reel_y, reel_z - 0.03) @ rot("Y", 90))
    # Line guides: thread wraps and an iron ring under the pole, closer together towards the tip.
    for t in (0.18, 0.4, 0.6, 0.76, 0.88, 0.96):
        z = 0.35 + (L - 0.35) * t
        r = 0.0115 + (0.0028 - 0.0115) * t ** 0.8
        m.add(lathe(m, [(r + 0.0012, z - 0.012), (r + 0.0012, z + 0.012)], 10, "hilo_verde", cap_bottom=False, cap_top=False))
        ring = 0.006 + 0.004 * (1 - t)
        m.add(torus(m, ring, 0.0011, center=(0, 0, 0), segs=10, sides=4, mat="hierro"),
              matrix=move(0, -(r + ring + 0.002), z) @ rot("Y", 90))
    m.add(torus(m, 0.0035, 0.001, center=(0, 0, 0), segs=10, sides=4, mat="hierro"), matrix=move(0, 0, L + 0.002) @ rot("Y", 90))
    return m.finish(40)


def lombrices():
    """A small wooden tin of wet earth with three worms curling over the rim."""
    m = Model("lombrices")
    m.add(lathe(m, [(0, 0), (0.055, 0), (0.058, 0.004), (0.058, 0.05), (0.052, 0.05), (0.052, 0.006), (0, 0.006)],
                20, "madera_media"))
    m.add(lathe(m, [(0.0595, 0.01), (0.0595, 0.018)], 20, "hierro_oscuro", cap_bottom=False, cap_top=False))  # iron band
    earth = lathe(m, [(0.052, 0.035), (0.04, 0.043), (0.02, 0.047), (0, 0.048)], 20, "tierra_humeda", cap_bottom=False)
    displace(earth, 0.004, 40, 17)
    m.add(earth)
    r = random.Random(5)
    for k in range(3):
        a = 2 * math.pi * k / 3 + r.uniform(-0.3, 0.3)
        pts, rad = [], []
        for i in range(9):  # from inside the earth, over the rim, curling down the side
            t = i / 8
            rr = 0.02 + 0.05 * t
            z = 0.046 + 0.012 * math.sin(math.pi * min(1, t * 1.4)) - (0.03 * max(0, t - 0.7) / 0.3)
            ang = a + 0.6 * t
            pts.append((rr * math.cos(ang), rr * math.sin(ang), z))
            rad.append(0.0045 * (1 - 0.35 * abs(t - 0.45)))
        m.add(sweep(m, pts, rad, 6, "lombriz"))
    return m.finish(40)



MODELS = {
    "trigo": trigo,
    "lingote_cobre": lingote_cobre,
    "antidoto": antidoto,
    "cantimplora": cantimplora,
    "cantimplora_llena": cantimplora_llena,
    "libro_cocinero": libro_cocinero,
    "mochila_grande": mochila_grande,
    "oreja_goblin": oreja_goblin,
    "esporas": esporas,
    "insignia_clan": insignia_clan,
    "seda_arana": seda_arana,
    "escama_pantano": escama_pantano,
    "escama_guiverno": escama_guiverno,
    "mercancia_robada": mercancia_robada,
    "esquirla_gargola": esquirla_gargola,
    "corazon_piedra": corazon_piedra,
    "lingote_viejo": lingote_viejo,
    "acero_maldito": acero_maldito,
    "cuerno_demonio": cuerno_demonio,
    "ala_murcielago": ala_murcielago,
    "chispa_fatua": frasco_chispa,
    "flor_lunar": flor_lunar,
    "velo_espectral": velo_espectral,
    "garra_necrofago": garra_necrofago,
    "esencia_sombra": frasco_sombra,
    "pocion_mana": pocion_mana,
    "pocion_vigor": pocion_vigor,
    "cana_pescar": cana_pescar,
    "lombrices": lombrices,
}
