"""Raw materials: log, oak planks, stone block, iron and copper ore, coal, ingot."""
import math
import random

import bmesh
from mathutils import Vector, noise

from comun import (Model, box, displace, faceted_rock, loft, mark_by_noise,
                   move, rot, seed_offset, sphere, sweep)

FOLDER = "Recursos"


def tronco():
    """Log lying along X: ridged bark, bark rim and growth rings on the ends."""
    m = Model("tronco")
    L, R, sides = 0.8, 0.13, 16
    off = seed_offset(21)

    def bark(a, x):
        c = Vector((math.cos(a) * 2.2, math.sin(a) * 2.2, x * 1.2))
        ridge = 0.09 * abs(noise.noise(Vector((math.cos(a) * 5, math.sin(a) * 5, x * 0.8)) + off))
        return 1 + 0.06 * noise.noise(c + off) + ridge

    def ring(x, r, xb):
        # end-cap rings reuse the bark outline of the rim at xb so they line up
        return [Vector((x, r * bark(a, xb) * math.cos(a), r * bark(a, xb) * math.sin(a)))
                for a in (2 * math.pi * j / sides for j in range(sides))]

    x0, x1 = -L / 2, L / 2
    taper = lambda x: R * (1 - 0.06 * (x - x0) / L)
    # end faces: slightly concave growth rings inside a rim of bark
    cap = [(0.006, 0.3), (0.003, 0.6), (0.001, 0.86), (0.0, 1.0)]
    rings = [ring(x0 + d, taper(x0) * f, x0) for d, f in cap]
    rings += [ring(x0 + L * k / 8, taper(x0 + L * k / 8), x0 + L * k / 8) for k in range(1, 8)]
    rings += [ring(x1 - d, taper(x1) * f, x1) for d, f in reversed(cap)]
    spans = (["madera_anillo", "madera_corte", "corteza"] + ["corteza"] * 8
             + ["corteza", "madera_corte", "madera_anillo"])
    bm = loft(m, rings, spans, start_pole=((x0 + 0.008, 0, 0), "madera_corte"),
              end_pole=((x1 - 0.008, 0, 0), "madera_corte"))
    m.add(bm, recalc=True)
    # a sawn-off branch stub showing its cut end
    pts = [(0.12, 0.0, 0.1), (0.14, 0.03, 0.15), (0.155, 0.05, 0.18)]
    stub = sweep(m, pts, [0.035, 0.028, 0.024], 7, "corteza")
    stub.faces.ensure_lookup_table()
    stub.faces[-1].material_index = m.mi("madera_corte")
    m.add(stub)
    return m.finish(40)


def tablones_roble():
    """Stack of eight oak planks in three layers, tied with two ropes."""
    m = Model("tablones_roble")
    r = random.Random(4)
    PL, PW, PT = 0.9, 0.15, 0.035
    ends = lambda n: "madera_corte" if abs(n.x) > 0.7 else None
    z = 0
    for layer, count in enumerate((3, 3, 2)):
        for k in range(count):
            y = (k - (count - 1) / 2) * (PW + 0.006)
            m.add(box(m, (PL + r.uniform(-0.05, 0.03), PW + r.uniform(-0.015, 0.0), PT),
                      center=(r.uniform(-0.025, 0.025), y, z + PT / 2), mat="madera_media",
                      bevel=0.005, face_mat=ends, rot_z=math.radians(r.uniform(-1.5, 1.5))))
        z += PT
    hw, h = 3 * (PW + 0.006) / 2 + 0.01, z + 0.008
    for x in (-0.28, 0.3):
        loop = [(x, -hw, -0.004), (x, hw, -0.004), (x, hw, h), (x, -hw, h)]
        pts = []
        for i in range(4):  # rounded rectangle path around the stack
            a, b = Vector(loop[i]), Vector(loop[(i + 1) % 4])
            pts += [a.lerp(b, 0.08), a.lerp(b, 0.92)]
        m.add(sweep(m, pts, [0.008] * len(pts), 6, "cuerda", closed=True))
    return m.finish(30)


def bloque_piedra():
    """Rough-cut stone block with chipped, uneven faces."""
    m = Model("bloque_piedra")
    bm = box(m, (0.42, 0.28, 0.24), center=(0, 0, 0.12), mat="piedra", bevel=0.025, segs=1)
    bmesh.ops.subdivide_edges(bm, edges=list(bm.edges), cuts=3, use_grid_fill=True)
    displace(bm, 0.016, 9, 31)
    displace(bm, 0.004, 40, 32)
    m.add(bm, flat=True)
    return m.finish(20)


def _ore(name, vein, nugget, seed):
    m = Model(name)
    bm = faceted_rock(m, 0.1, (1.25, 1.0, 0.8), seed, "roca_oscura", rough=0.3, subdiv=2)
    mark_by_noise(m, bm, vein, 22, 0.25, seed + 1)
    bm.normal_update()
    r = random.Random(seed)
    tops = [v for v in bm.verts if v.normal.z > -0.1 and v.co.z > -0.02]
    r.shuffle(tops)
    for v in tops[:6]:  # nuggets poking out of the rock
        nb = faceted_rock(m, r.uniform(0.016, 0.026), (1, 1, 0.9), seed + v.index, nugget,
                          rough=0.25, subdiv=1, flat_bottom=2)
        nb.transform(move(*(v.co * 0.98)))
        m.add(nb, flat=True)
    m.add(bm, flat=True)
    return m.finish(20)


def mineral_hierro():
    """Dark rock with rust-red veins and rusty iron nuggets."""
    return _ore("mineral_hierro", "veta_hierro", "veta_hierro", 41)


def mineral_cobre():
    """Dark rock with green malachite veins and bright copper nuggets."""
    return _ore("mineral_cobre", "veta_cobre", "cobre", 51)


def carbon():
    """Pile of glossy, angular coal lumps."""
    m = Model("carbon")
    lumps = [(0, 0, 0.05, 0.075), (0.08, 0.03, 0.04, 0.055), (-0.07, 0.05, 0.035, 0.05),
             (0.02, -0.08, 0.035, 0.05), (0.03, 0.02, 0.1, 0.05)]
    for k, (x, y, z, rad) in enumerate(lumps):
        bm = faceted_rock(m, rad, (1.2, 1.0, 0.85), 60 + k, "carbon", rough=0.4, subdiv=1)
        bm.transform(move(x, y, z) @ rot("Z", 40 * k))
        m.add(bm, flat=True)
    return m.finish(15)


def lingote_hierro():
    """Trapezoid iron ingot with bevelled edges and a stamped mark on top."""
    m = Model("lingote_hierro")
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
        f.material_index = m.mi("hierro")
    m.add(bm)
    return m.finish(35)


MODELS = {
    "tronco": tronco,
    "tablones_roble": tablones_roble,
    "bloque_piedra": bloque_piedra,
    "mineral_hierro": mineral_hierro,
    "mineral_cobre": mineral_cobre,
    "carbon": carbon,
    "lingote_hierro": lingote_hierro,
}
