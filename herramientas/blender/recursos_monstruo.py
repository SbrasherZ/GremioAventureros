"""Forage and monster drops named in Narrativa.json: herbs, swamp herb, wolf
pelt, slime gel jar, curved fang, ogre fang, ancient bone."""
import math
import random

import bmesh
from mathutils import Matrix, Vector, noise

from comun import (Model, displace, double_side, lathe, move, rot, seed_offset,
                   sweep, torus, uv_sphere)

FOLDER = "Recursos"
UP = Vector((0, 0, 1))


def leaf(m, base, direction, length, width, mat, droop=0.0, fold=0.25):
    """Lanceolate leaf facing up, slightly folded along the midrib, two-sided."""
    d = Vector(direction).normalized()
    side = d.cross(UP).normalized()
    up = side.cross(d).normalized()
    if up.z < 0:
        up = -up
    bm = bmesh.new()
    rows = []
    for t, w in ((0.0, 0.0), (0.3, 1.0), (0.65, 0.75), (1.0, 0.0)):
        c = Vector(base) + d * length * t - up * droop * t * t
        if w == 0:
            rows.append([bm.verts.new(c)])
        else:
            hw = width * w / 2
            rows.append([bm.verts.new(c + side * hw - up * hw * fold),
                         bm.verts.new(c + up * hw * fold * 0.3),
                         bm.verts.new(c - side * hw - up * hw * fold)])
    (b,), r1, r2, (tip,) = rows
    faces = [(b, r1[1], r1[0]), (b, r1[2], r1[1]),
             (r1[0], r1[1], r2[1], r2[0]), (r1[1], r1[2], r2[2], r2[1]),
             (r2[0], r2[1], tip), (r2[1], r2[2], tip)]
    idx = m.mi(mat)
    for f in faces:
        bm.faces.new(f).material_index = idx
    bm.normal_update()
    if sum(f.normal.dot(up) for f in bm.faces) < 0:
        bmesh.ops.reverse_faces(bm, faces=bm.faces)
    return double_side(bm, 0.0015)


def _bundle(name, leaf_mat, stems, leaf_len, leaf_w, leaves_per_stem, seed):
    """Bundle of herbs lying along +X, stems gathered and tied with string."""
    m = Model(name)
    r = random.Random(seed)
    tie_x = -0.07
    for s in range(stems):
        f = (s / (stems - 1) - 0.5) if stems > 1 else 0
        y0, z0 = f * 0.02, 0.012 + r.uniform(0, 0.012)
        tip = Vector((r.uniform(0.0, 0.05), f * 0.11 + r.uniform(-0.01, 0.01), z0 + r.uniform(0, 0.02)))
        pts = [Vector((-0.14 + r.uniform(0, 0.015), y0 * 0.8, z0)), Vector((tie_x, y0, z0)), tip]
        m.add(sweep(m, pts, [0.0035, 0.0035, 0.0025], 5, "tallo"))
        stem_dir = (tip - pts[1]).normalized()
        for k in range(leaves_per_stem):
            t = 0.35 + 0.65 * k / max(1, leaves_per_stem - 1)
            base = pts[1].lerp(tip, t)
            ang = math.radians((35 if k % 2 else -35) + r.uniform(-12, 12))
            if k == leaves_per_stem - 1:
                ang = math.radians(r.uniform(-8, 8))
            dvec = Vector((stem_dir.x * math.cos(ang) - stem_dir.y * math.sin(ang),
                           stem_dir.x * math.sin(ang) + stem_dir.y * math.cos(ang),
                           0.25))
            m.add(leaf(m, base, dvec, leaf_len * r.uniform(0.8, 1.15), leaf_w, leaf_mat,
                       droop=0.012))
    tie = torus(m, 0.016, 0.0035, segs=12, sides=5, mat="cuerda", sy=1.0)
    m.add(tie, matrix=move(tie_x, 0, 0.02) @ rot("Y", 90))
    return m.finish(50)


def hierbas():
    """Bundle of medicinal herbs with broad green leaves."""
    return _bundle("hierbas", "hoja_verde", 7, 0.06, 0.022, 4, 71)


def hierba_cienaga():
    """Bundle of swamp herb: long, narrow, grey-green reed leaves."""
    return _bundle("hierba_cienaga", "hoja_cienaga", 8, 0.13, 0.012, 3, 72)


def piel_lobo():
    """Stretched wolf pelt lying flat: legs, tail, darker spine, leather back."""
    m = Model("piel_lobo")
    M, K, thick = 40, 5, 0.016
    off = seed_offset(81)
    lobes = [(0.0, 0.07, 0.4), (0.85, 0.1, 0.24), (-0.85, 0.1, 0.24),
             (math.pi - 0.8, 0.11, 0.24), (math.pi + 0.8, 0.11, 0.24), (math.pi, 0.17, 0.13)]

    def radius(th):
        a, b = 0.3, 0.19
        r = a * b / math.hypot(b * math.cos(th), a * math.sin(th))
        for c, amp, wid in lobes:
            dth = math.atan2(math.sin(th - c), math.cos(th - c))
            r += amp * math.exp(-(dth / wid) ** 2)
        return r * (1 + 0.02 * noise.noise(Vector((math.cos(th) * 6, math.sin(th) * 6, 0)) + off))

    def height(x, y):
        return 0.012 * (1 + noise.noise(Vector((x * 5, y * 5, 0.5)) + off))

    bm = bmesh.new()
    top, bot = [], []
    for k in range(K + 1):
        f = k / K
        rt, rb = [], []
        for j in range(M if k else 1):
            th = 2 * math.pi * j / M
            x, y = f * radius(th) * math.cos(th), f * radius(th) * math.sin(th)
            z = height(x, y) * (1 - 0.3 * f)
            rt.append(bm.verts.new((x, y, z + thick)))
            rb.append(bm.verts.new((x, y, z)))
        top.append(rt)
        bot.append(rb)
    fur, dark, back = m.mi("pelo_lobo"), m.mi("pelo_lobo_oscuro"), m.mi("cuero_claro")
    for layer, idx in ((top, fur), (bot, back)):
        for k in range(K):
            for j in range(M):
                jn = (j + 1) % M
                vs = ((layer[0][0], layer[1][j], layer[1][jn]) if k == 0 else
                      (layer[k][j], layer[k + 1][j], layer[k + 1][jn], layer[k][jn]))
                f = bm.faces.new(vs)
                f.material_index = idx
                c = f.calc_center_median()
                if idx == fur and abs(c.y) < 0.045 and c.x > -0.3:
                    f.material_index = dark  # darker stripe down the spine
                if idx == fur and c.x < -0.36:
                    f.material_index = dark  # dark tail tip
    for j in range(M):
        jn = (j + 1) % M
        bm.faces.new((top[K][j], bot[K][j], bot[K][jn], top[K][jn])).material_index = fur
    m.add(bm, recalc=True)
    return m.finish(40)


def gel_slime():
    """Squat glass jar full of green slime gel that bulges out of the mouth.
    The gel is the outer surface below the fill line, so it reads even if the
    glass ends up opaque."""
    m = Model("gel_slime")
    prof = [(0, 0), (0.045, 0), (0.055, 0.008), (0.06, 0.035), (0.06, 0.08),
            (0.054, 0.097), (0.045, 0.106), (0.048, 0.113), (0.042, 0.116),
            (0.039, 0.108), (0.03, 0.12), (0.015, 0.13), (0, 0.133)]
    spans = ["vidrio", "vidrio", "gel_slime", "gel_slime", "vidrio", "vidrio", "vidrio",
             "vidrio", "vidrio", "gel_slime", "gel_slime", "gel_slime"]
    off = seed_offset(91)

    def rf(i, a):
        if i >= 10:  # wobbly gel dome
            return 1 + 0.18 * noise.noise(Vector((math.cos(a) * 2, math.sin(a) * 2, i)) + off)
        return 1.0
    m.add(lathe(m, prof, 16, "vidrio", rfunc=rf, span_mats=spans))
    drip = uv_sphere(m, 0.012, "gel_slime", segs=8, rings=6)
    m.add(drip, matrix=move(0.052, 0, 0.098) @ rot("Y", 25) @ Matrix.Diagonal((0.7, 0.8, 1.6, 1)))
    return m.finish(40)


def _fang(name, length, base_r, sweep_deg, wrap):
    m = Model(name)
    T = math.radians(sweep_deg)
    R = length / T
    n, flat = 12, 0.85
    pts, radii = [], []
    for i in range(n):
        t = i / (n - 1)
        a = T * t
        rad = base_r * (1 - t) ** 0.75 + 0.0015
        pts.append((R * math.sin(a), R * (1 - math.cos(a)), rad * flat + 0.25 * base_r * t * t))
        radii.append(rad)
    m.add(sweep(m, pts, radii, 8, "hueso", flatten=flat))
    if wrap:  # leather strap wound round the root
        for i in range(3):
            p = Vector(pts[i]).lerp(Vector(pts[i + 1]), 0.5)
            band = torus(m, radii[i] * 1.0, 0.006, segs=12, sides=5, mat="cuero")
            d = (Vector(pts[i + 1]) - Vector(pts[i])).normalized()
            band.transform(move(*p) @ d.to_track_quat("Z", "Y").to_matrix().to_4x4())
            m.add(band)
    return m.finish(40)


def colmillo_curvo():
    """Curved boar tusk, ivory, lying on its side."""
    return _fang("colmillo_curvo", 0.2, 0.02, 80, False)


def colmillo_ogro():
    """Big ogre fang with a leather strap round the root."""
    return _fang("colmillo_ogro", 0.38, 0.042, 55, True)


def hueso_antiguo():
    """Old long bone: knobbed ends, slightly lumpy shaft."""
    m = Model("hueso_antiguo")
    zc = 0.03
    pts = [(x, 0, zc) for x in (-0.13, -0.07, 0.0, 0.07, 0.13)]
    shaft = sweep(m, pts, [0.021, 0.016, 0.015, 0.016, 0.021], 8, "hueso")
    displace(shaft, 0.002, 40, 101)
    m.add(shaft)
    for sx in (-1, 1):
        for sy in (-1, 1):
            knob = uv_sphere(m, 0.028, "hueso", segs=10, rings=7)
            displace(knob, 0.003, 50, 102 + sx + 3 * sy)
            m.add(knob, matrix=move(sx * 0.14, sy * 0.02, zc))
    return m.finish(40)


MODELS = {
    "hierbas": hierbas,
    "hierba_cienaga": hierba_cienaga,
    "piel_lobo": piel_lobo,
    "gel_slime": gel_slime,
    "colmillo_curvo": colmillo_curvo,
    "colmillo_ogro": colmillo_ogro,
    "hueso_antiguo": hueso_antiguo,
}
