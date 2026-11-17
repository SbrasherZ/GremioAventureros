"""Fixed props: crate, barrel, tied sack, coin pile, coin pouch, potion."""
import math
import random

from mathutils import Vector, noise

from comun import (Model, box, displace, hoop, lathe, move, rot, seed_offset,
                   staves, sweep, torus, uv_sphere)

FOLDER = "Objetos"


def caja():
    """0.5 m wooden crate: dark frame, light planks with gaps, iron corners."""
    m = Model("caja")
    S, F = 0.5, 0.05
    h = S / 2
    m.add(box(m, (S - 0.02, S - 0.02, S - 0.02), center=(0, 0, h), mat="madera_media"))
    pw, gap, pt = (S - 2 * F - 2 * 0.008) / 3, 0.008, 0.012
    for k in range(3):  # planks on the four sides and the lid
        o = -S / 2 + F + pw / 2 + k * (pw + gap)
        for ax, sgn in (("x", 1), ("x", -1), ("y", 1), ("y", -1)):
            c = sgn * (S / 2 - 0.01 - pt / 2 + 0.006)
            size = (pt, S - 2 * F, pw) if ax == "x" else (S - 2 * F, pt, pw)
            ctr = (c, 0, h + o) if ax == "x" else (0, c, h + o)
            m.add(box(m, size, center=ctr, mat="madera_clara", bevel=0.002))
        m.add(box(m, (S - 2 * F, pw, pt), center=(0, o, S - 0.01 - pt / 2 + 0.006),
                  mat="madera_clara", bevel=0.002))
    for a in (-1, 1):  # the twelve frame beams
        for b in (-1, 1):
            m.add(box(m, (S, F, F), center=(0, a * (h - F / 2), h + b * (h - F / 2)),
                      mat="madera_oscura", bevel=0.006))
            m.add(box(m, (F, S, F), center=(a * (h - F / 2), 0, h + b * (h - F / 2)),
                      mat="madera_oscura", bevel=0.006))
            m.add(box(m, (F, F, S), center=(a * (h - F / 2), b * (h - F / 2), h),
                      mat="madera_oscura", bevel=0.006))
    c = h - F / 2 + 0.004
    for a in (-1, 1):  # iron corner caps
        for b in (-1, 1):
            for z in (F / 2 - 0.004, S - F / 2 + 0.004):
                m.add(box(m, (F + 0.012, F + 0.012, F + 0.012), center=(a * c, b * c, z),
                          mat="hierro_oscuro"))
    return m.finish(30)


def barril():
    """0.9 m barrel: sixteen bulged staves, four iron hoops, recessed lids."""
    m = Model("barril")
    H, re, rm, n = 0.9, 0.25, 0.3, 16
    prof = [(re + (rm - re) * math.sin(math.pi * z / H), z) for z in
            (H * k / 6 for k in range(7))]
    r = random.Random(7)
    shades = ["madera_clara" if r.random() < 0.25 else "madera_media" for _ in range(n)]
    for bm in staves(m, prof, n, 0.03, lambda s: shades[s], gap=0.01):
        m.add(bm, recalc=True)
    for z in (0.035, H - 0.035):  # lids sit inside the stave ends
        m.add(lathe(m, [(re - 0.02, z - 0.015), (re - 0.02, z + 0.015)], n, "madera_media"))
    for z in (0.07, 0.24, H - 0.24, H - 0.07):
        rz = re + (rm - re) * math.sin(math.pi * z / H)
        m.add(hoop(m, rz + 0.002, z, h=0.035, t=0.008, segs=n))
    return m.finish(30)


def _bag(m, prof, segs, mat, neck_z, seed, lean=0.0):
    """Lathe a cloth bag whose folds gather toward the neck."""
    off = seed_offset(seed)
    top = prof[-1][1]

    def rf(i, a):
        z = prof[i][1]
        g = max(0.0, 1 - abs(z - neck_z) / (neck_z * 0.6))  # fold strength near neck
        c = Vector((math.cos(a), math.sin(a), z * 3))
        k = 1 + 0.03 * noise.noise(c * 2 + off)
        k += (0.02 + 0.09 * g) * math.sin(a * 7 + 1.5 * noise.noise(c + off))
        if z > neck_z:  # ragged tuft above the tie
            k += 0.25 * noise.noise(Vector((math.cos(a) * 3, math.sin(a) * 3, z * 20)) + off)
        return k
    bm = lathe(m, prof, segs, mat, rfunc=rf)
    for v in bm.verts:  # the bag slumps to one side
        v.co.x += lean * (v.co.z / top) ** 2
    return bm


def saco():
    """Burlap sack tied at the neck with a rope."""
    m = Model("saco")
    prof = [(0, 0), (0.13, 0), (0.2, 0.04), (0.23, 0.15), (0.22, 0.3), (0.17, 0.43),
            (0.09, 0.51), (0.05, 0.55), (0.048, 0.575), (0.09, 0.62), (0.1, 0.64),
            (0.06, 0.648), (0, 0.642)]
    m.add(_bag(m, prof, 20, "tela_saco", 0.56, 111, lean=0.03))
    m.add(torus(m, 0.056, 0.011, center=(0.024, 0, 0.563), segs=14, sides=6, mat="cuerda"))
    m.add(sweep(m, [(0.08, 0.0, 0.56), (0.11, 0.02, 0.5), (0.12, 0.03, 0.43)],
                [0.009, 0.009, 0.008], 6, "cuerda"))
    return m.finish(45)


def _coin(m, mat, r=0.013, t=0.0028):
    return lathe(m, [(r, 0), (r, t)], 10, mat)


def pila_monedas():
    """Small pile of gold, silver and copper coins: two stacks and loose ones."""
    m = Model("pila_monedas")
    rnd = random.Random(12)
    t = 0.0028
    for (x, y, count, mat) in ((0.0, 0.0, 7, "oro"), (0.032, 0.012, 4, "plata"),
                               (-0.018, 0.03, 3, "cobre")):
        for k in range(count):
            m.add(_coin(m, mat), matrix=move(x + rnd.uniform(-0.002, 0.002),
                                              y + rnd.uniform(-0.002, 0.002), k * t))
    loose = ["oro", "oro", "plata", "plata", "cobre", "cobre", "oro", "plata", "cobre"]
    for k, mat in enumerate(loose):
        a = 2 * math.pi * k / len(loose) + rnd.uniform(-0.2, 0.2)
        d = rnd.uniform(0.045, 0.075)
        tilt = rnd.uniform(0, 25) if k % 3 == 0 else 0
        m.add(_coin(m, mat), matrix=move(d * math.cos(a), d * math.sin(a), 0.0045 * (tilt > 0))
              @ rot("Z", math.degrees(a)) @ rot("Y", tilt))
    return m.finish(40)


def bolsa_monedas():
    """Leather coin pouch with drawstring, a few coins spilled beside it."""
    m = Model("bolsa_monedas")
    prof = [(0, 0), (0.04, 0), (0.066, 0.02), (0.076, 0.05), (0.068, 0.085),
            (0.045, 0.11), (0.024, 0.124), (0.023, 0.132), (0.04, 0.146),
            (0.043, 0.151), (0.028, 0.154), (0, 0.15)]
    m.add(_bag(m, prof, 16, "cuero", 0.127, 121))
    m.add(torus(m, 0.026, 0.004, center=(0, 0, 0.127), segs=12, sides=5, mat="cuerda"))
    for sy in (-1, 1):  # drawstring ends with knots
        end = (0.03, sy * 0.012, 0.02)
        m.add(sweep(m, [(0.025, sy * 0.008, 0.127), (0.045, sy * 0.012, 0.09), end],
                    [0.0035] * 3, 5, "cuerda"))
        knot = uv_sphere(m, 0.007, "cuerda", segs=8, rings=5)
        m.add(knot, matrix=move(*end))
    for k, (x, y, mat) in enumerate(((0.1, 0.02, "oro"), (0.095, -0.03, "plata"),
                                     (0.125, -0.005, "oro"))):
        m.add(_coin(m, mat), matrix=move(x, y, 0) @ rot("Z", 30 * k))
    return m.finish(45)


def pocion():
    """Round flask of red potion with a cork and a string round the neck.
    The liquid is the outer surface below the fill line, so the colour reads
    even if the glass is opaque."""
    m = Model("pocion")
    prof = [(0, 0), (0.028, 0.002), (0.052, 0.022), (0.06, 0.05), (0.057, 0.075),
            (0.046, 0.097), (0.024, 0.113), (0.019, 0.125), (0.019, 0.15),
            (0.024, 0.153), (0.024, 0.158), (0.016, 0.158), (0, 0.158)]
    spans = ["pocion_roja"] * 4 + ["vidrio"] * 8
    m.add(lathe(m, prof, 16, "vidrio", span_mats=spans))
    cork = [(0.0145, 0.15), (0.0165, 0.175), (0.0185, 0.185), (0.0165, 0.19), (0, 0.19)]
    m.add(lathe(m, cork, 10, "corcho"))
    m.add(torus(m, 0.0205, 0.0025, center=(0, 0, 0.135), segs=12, sides=4, mat="cuerda"))
    return m.finish(35)


MODELS = {
    "caja": caja,
    "barril": barril,
    "saco": saco,
    "pila_monedas": pila_monedas,
    "bolsa_monedas": bolsa_monedas,
    "pocion": pocion,
}
