"""Food and ingredients: bread, flour sack, salt, yeast, water bucket."""
import math
import random

from mathutils import Vector, noise

from comun import (Model, box, displace, hoop, lathe, loft, move, rot,
                   seed_offset, staves, sweep, torus)

FOLDER = "Recursos"


def _sgnpow(x, p):
    return math.copysign(abs(x) ** p, x)


def pan():
    """Bread loaf, 0.27 m, blunt ends, three diagonal scores showing crumb."""
    m = Model("pan")
    L, W, top, bottom = 0.27, 0.13, 0.075, 0.018
    nu, nv = 30, 18
    cuts = [-0.075, 0.0, 0.075]
    slant = math.tan(math.radians(28))
    width, depth = 0.011, 0.012
    rings, in_cut = [], set()
    for i in range(1, nu):
        u = i / nu
        x = L / 2 * (2 * u - 1)
        s = (1 - (2 * u - 1) ** 2) ** 0.38
        ring = []
        for j in range(nv):
            v = 2 * math.pi * j / nv
            y = W / 2 * s * _sgnpow(math.cos(v), 0.75)
            zr = _sgnpow(math.sin(v), 0.8)
            z = (zr * top if zr > 0 else zr * bottom) * s ** 0.6
            if zr > 0.35 and abs(y) < W * 0.36:
                for c in cuts:
                    q = abs((x - c) - y * slant)
                    if q < width:
                        z -= depth * (1 - q / width) * zr
                        in_cut.add((i - 1, j))
                    elif q < width * 1.8:
                        z += 0.003 * zr  # crust lips beside the cut
            ring.append(Vector((x, y, z)))
        rings.append(ring)
    bm = loft(m, rings, "pan_corteza", start_pole=((-L / 2, 0, 0.004), "pan_corteza"),
              end_pole=((L / 2, 0, 0.004), "pan_corteza"))
    # faces whose four corners are inside a cut show the crumb
    miga = m.mi("pan_miga")
    bm.verts.ensure_lookup_table()
    for f in bm.faces:
        idx = [v.index for v in f.verts]
        if len(idx) == 4 and all(k < len(rings) * nv and (k // nv, k % nv) in in_cut for k in idx):
            f.material_index = miga
    displace(bm, 0.0025, 30, 11)
    m.add(bm)
    return m.finish(40)


def saco_harina():
    """Open burlap sack, rolled rim, flour heaped inside."""
    m = Model("saco_harina")
    prof = [(0, 0), (0.13, 0), (0.195, 0.03), (0.225, 0.12), (0.228, 0.24),
            (0.215, 0.36), (0.2, 0.44), (0.196, 0.47),  # outer wall
            (0.18, 0.47), (0.178, 0.44),  # inner lip down to the flour
            (0.15, 0.45), (0.1, 0.475), (0.05, 0.49), (0, 0.495)]
    spans = ["tela_saco"] * 9 + ["harina"] * 4
    off = seed_offset(3)

    def rf(i, a):
        z = prof[i][1]
        c = Vector((math.cos(a), math.sin(a), z * 2))
        k = 1 + 0.035 * noise.noise(c * 2.5 + off)
        if i <= 7:  # cloth folds and a slump toward +x low on the sack
            k += 0.025 * math.sin(a * 7 + 2 * noise.noise(c + off))
            k += 0.05 * max(0.0, math.cos(a)) * math.sin(math.pi * min(z / 0.4, 1))
        else:
            k += 0.04 * noise.noise(c * 6 + off)
        return k

    m.add(lathe(m, prof, 20, "tela_saco", rfunc=rf, span_mats=spans))
    rim = torus(m, 0.2, 0.018, center=(0, 0, 0.468), segs=20, sides=6, mat="tela_saco")
    displace(rim, 0.006, 20, 4)
    m.add(rim)
    return m.finish(50)


def sal():
    """Small turned bowl heaped with coarse salt, a few loose crystals."""
    m = Model("sal")
    bowl = [(0, 0), (0.045, 0), (0.05, 0.004), (0.068, 0.03), (0.076, 0.052),
            (0.074, 0.058), (0.068, 0.056), (0.058, 0.03), (0, 0.022)]
    m.add(lathe(m, bowl, 18, "madera_clara"))
    heap = [(0.064, 0.048), (0.05, 0.07), (0.03, 0.085), (0, 0.092)]
    hb = lathe(m, heap, 14, "sal", cap_bottom=True, cap_top=False)
    displace(hb, 0.006, 90, 7)
    m.add(hb, flat=True)
    r = random.Random(5)
    for k in range(4):
        a = r.uniform(0, 6.28)
        c = box(m, (0.012, 0.012, 0.012), mat="sal")
        m.add(c, flat=True, matrix=move(0.095 * math.cos(a), 0.095 * math.sin(a), 0.006)
              @ rot("Z", r.uniform(0, 90)) @ rot("X", r.uniform(0, 40)))
    return m.finish(40)


def levadura():
    """Clay jar with a linen cloth tied over its mouth."""
    m = Model("levadura")
    jar = [(0, 0), (0.042, 0), (0.058, 0.025), (0.065, 0.07), (0.058, 0.1),
           (0.042, 0.118), (0.04, 0.13), (0.046, 0.136), (0.046, 0.14), (0, 0.14)]
    m.add(lathe(m, jar, 18, "ceramica"))
    cloth = [(0.047, 0.108), (0.05, 0.118), (0.044, 0.128), (0.05, 0.14), (0.05, 0.148),
             (0.04, 0.156), (0.02, 0.16), (0, 0.161)]
    off = seed_offset(9)

    def rf(i, a):
        if i == 0:  # scalloped hem
            return 1.2 + 0.12 * math.sin(a * 6) + 0.05 * noise.noise(Vector((a, 0, 0)) + off)
        if i == 1:
            return 1.08 + 0.05 * math.sin(a * 6)
        return 1.0
    m.add(lathe(m, cloth, 18, "tela_lino", rfunc=rf, cap_bottom=False))
    m.add(torus(m, 0.046, 0.004, center=(0, 0, 0.128), segs=18, sides=5, mat="cuerda"))
    return m.finish(45)


def cubo_agua():
    """Wooden bucket: tapered staves, two iron hoops, rope handle, water."""
    m = Model("cubo_agua")
    n = 12
    prof = [(0.118, 0.0), (0.135, 0.15), (0.15, 0.29)]
    for bm in staves(m, prof, n, 0.014, lambda s: "madera_clara" if s % 4 else "madera_media"):
        m.add(bm, recalc=True)
    floor = lathe(m, [(0.11, 0.015), (0.11, 0.035)], n, "madera_media")
    m.add(floor)
    water = lathe(m, [(0.142, 0.24), (0, 0.24)], n, "agua", cap_bottom=False, cap_top=False)
    m.add(water)
    for z, r in ((0.05, 0.1235), (0.245, 0.146)):
        m.add(hoop(m, r, z, h=0.025, segs=n))
    # rope handle arching over the bucket, tied to two lugs
    pts = [(0.162 * math.cos(math.pi * t / 10), 0, 0.25 + 0.16 * math.sin(math.pi * t / 10))
           for t in range(11)]
    m.add(sweep(m, pts, [0.008] * len(pts), 6, "cuerda"))
    for sx in (-1, 1):
        m.add(box(m, (0.02, 0.03, 0.05), center=(sx * 0.155, 0, 0.255), mat="madera_media",
                  bevel=0.004))
    return m.finish(30)


MODELS = {
    "pan": pan,
    "saco_harina": saco_harina,
    "sal": sal,
    "levadura": levadura,
    "cubo_agua": cubo_agua,
}
