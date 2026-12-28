"""The two civil hats (GarmentStyles.HeadStyles), women and men: a braided straw hat with a ribbon (`sombrero_paja`) and a
red knitted cap with a turned-up cuff (`sombrero_gorro`). Same head frame as sombrero_mago.py, so Unity tucks the hair alike.

    python sombreros_civiles.py mapas                                              2K maps (Pillow, no Blender)
    blender --background --factory-startup --python sombreros_civiles.py -- [m] [sombrero_paja|sombrero_gorro export]
"""
import math
import os
import shutil
import sys

import numpy as np

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
RES = os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Armaduras")
TEX = os.path.join(RES, "texturas")
TAU = 2 * math.pi
REP = 5.0            # tiles per m (ArmourImport's row): a tile is 20 cm
TURN = 0.6           # m of U round the head: three whole tiles

# (share of the band's radius, m over the band plane)
STRAW_CROWN = [(1.0, -0.004), (1.0, 0.030), (0.995, 0.055), (0.97, 0.076), (0.90, 0.094), (0.74, 0.107), (0.50, 0.113), (0.25, 0.1155), (0.015, 0.116)]
STRAW_THICK, BRIM, BRIM_DROOP, BRIM_WAVE = 0.003, 0.105, 0.016, 0.004
RIBBON = (0.001, 0.030)
CAP_CROWN = [(1.0, 0.0), (1.03, 0.026), (1.02, 0.050), (0.95, 0.074), (0.83, 0.096), (0.65, 0.115), (0.43, 0.129), (0.20, 0.137), (0.015, 0.139)]
CAP_THICK, CAP_LEAN = 0.004, 0.048   # m; the slouch: m the tip falls back
CUFF = (-0.012, 0.030, 0.0085)       # from, to, how far it stands out (m)
CUFF_RIBS, CUFF_BACK = 40, 0.014     # knit ribs round it; m it sits lower at the nape


def maps(size=2048):
    from PIL import Image
    y, x = (np.mgrid[0:size, 0:size] + 0.5) / size
    rng = np.random.default_rng(7)

    def save(name, rgb, h, smooth, k):
        Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8)).save(os.path.join(TEX, name + "_base.png"))
        gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2 * k
        gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2 * k
        n = np.dstack([-gx, gy, np.ones_like(h)])           # images go down, V goes up
        n /= np.linalg.norm(n, axis=2, keepdims=True)
        Image.fromarray(((n * 0.5 + 0.5) * 255).astype(np.uint8)).save(os.path.join(TEX, name + "_nor.png"))
        ms = np.zeros((size, size, 4))
        ms[..., 3] = smooth
        Image.fromarray((np.clip(ms, 0, 1) * 255).astype(np.uint8), "RGBA").save(os.path.join(TEX, name + "_ms.png"))

    # straw: rows of flat herringbone braid sewn edge over edge
    rows, straws = 16, 34
    v = y * rows
    row = v.astype(int)
    q = v - row
    s = x * straws + np.abs(q - 0.5) * 2.4 + row * 0.37
    s = np.where(q > 0.5, s + 0.5, s)
    i, p = np.floor(s).astype(int) % straws, s - np.floor(s)
    tone = rng.random((rows * 2, straws))[row * 2 + (q > 0.5), i]
    round_ = np.sqrt(np.clip(1 - (2 * p - 1) ** 2, 0, 1))
    edge = np.clip(np.minimum(q, 1 - q) / 0.10, 0, 1) ** 0.5 * np.clip(np.abs(q - 0.5) / 0.04 + 0.55, 0, 1)
    h = round_ * edge + 0.35 * (1 - q)
    fibre = 0.04 * np.sin(TAU * p * 5 + tone * 9)
    light = (0.62 + 0.38 * round_) * (0.55 + 0.45 * edge) * (0.80 + 0.24 * tone) + fibre
    hue = np.array([0.90, 0.75, 0.43]) + (tone[..., None] - 0.5) * np.array([0.02, 0.07, 0.12])
    save("sombrero_paja", hue * light[..., None], h, 0.22 + 0.18 * round_ * edge, 9.0)

    # knit: stockinette, two leaning leaves a stitch
    cols, rws = 30, 38
    u, w = x * cols, y * rws
    c = np.floor(u).astype(int) % cols
    a = u - np.floor(u)
    side = np.where(a < 0.5, -1.0, 1.0)
    lean = np.abs(a - 0.5) * 2                # 0 in the stitch's middle, 1 at its sides
    t = w - (1 - lean) * 0.85
    j = np.floor(t).astype(int) % rws
    b = t - np.floor(t)
    leaf = np.clip(1 - ((lean - 0.5) / 0.52) ** 2, 0, 1) * np.clip(1 - ((b - 0.5) / 0.56) ** 2, 0, 1)
    h = np.sqrt(leaf)
    ply = 0.05 * np.sin(TAU * (b * 2 + lean * side * 1.5))
    fuzz = rng.normal(0, 0.030, (size, size))
    fuzz = (fuzz + np.roll(fuzz, 1, 0) + np.roll(fuzz, 1, 1)) / 1.7
    wool = rng.random((rws, cols))[j, c]
    light = (0.40 + 0.60 * h) * (0.92 + 0.12 * wool) + ply * h + fuzz
    save("sombrero_gorro", np.array([0.70, 0.135, 0.125]) * light[..., None], h + ply * 0.6, 0.10 + 0.06 * h, 8.0)
    print("mapas en", os.path.normpath(TEX))


if "mapas" in sys.argv:
    maps()
    sys.exit(0)

import bpy  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import gotica_casco as gc  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import sombrero_mago as sm  # noqa: E402


def curve(points, n):
    """Points of a profile, evenly spaced along it and rounded off (Catmull-Rom)."""
    P = np.array(points, float)
    Q = np.vstack([2 * P[0] - P[1], P, 2 * P[-1] - P[-2]])
    out = []
    for k in range(len(P) - 1):
        f = np.linspace(0, 1, 40, endpoint=False)[:, None]
        a, b, c, d = Q[k:k + 4]
        out.append(0.5 * (2 * b + (c - a) * f + (2 * a - 5 * b + 4 * c - d) * f ** 2 + (3 * b - a - 3 * c + d) * f ** 3))
    X = np.vstack(out + [P[-1:]])
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(X * [0.1, 1], axis=0), axis=1))])
    q = np.linspace(0, s[-1], n)
    return np.stack([np.interp(q, s, X[:, 0]), np.interp(q, s, X[:, 1])], 1)


def ring(M, P, mat, out, v0=0.0, turn=TURN):
    """A closed grid P (azimuth x row) with its normals towards `out` (+1: away from the axis and up) and U round it."""
    du = np.roll(P[:-1], -1, 0) - np.roll(P[:-1], 1, 0)
    dv = np.gradient(P[:-1], axis=1)
    N = np.cross(du, dv)
    N /= np.maximum(np.linalg.norm(N, axis=2, keepdims=True), 1e-9)
    N = np.concatenate([N, N[:1]]) * out
    nu, nv = P.shape[:2]
    s = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(P[0], axis=0), axis=1))])
    U = np.dstack([np.repeat(np.linspace(0, turn, nu)[:, None], nv, 1), np.repeat((s + v0)[None], nu, 0)])
    M.grid(P, mat, N, U, turn=turn, closed=True)


def tube_rows(centre_r, centre_h, r, n=7):
    g = np.linspace(0, TAU, n)
    return centre_r[:, None] + r * np.cos(g), centre_h[:, None] + r * np.sin(g)


def straw(M, head, a, R):
    rad = sm.radial(a)

    def at(r, h):
        return rad[:, None] * r[..., None] + np.array([0, 0, 1.0]) * h[..., None]

    prof = curve(STRAW_CROWN, 22)
    H = np.repeat(prof[None, :, 1], len(a), 0)
    ring(M, at(R[:, None] * prof[:, 0], H), 0, 1)
    ring(M, at(np.maximum(R[:, None] * prof[:, 0] - STRAW_THICK, 0.001), H - STRAW_THICK * np.linspace(0, 1, 22)), 0, -1)
    w = np.linspace(0, 1, 11)
    wave = BRIM_WAVE * (np.sin(3 * a + 0.8) + 0.5 * np.sin(5 * a))
    width = BRIM * (1 + 0.05 * np.cos(2 * a))
    h = -0.004 - BRIM_DROOP * w ** 1.6 + wave[:, None] * w ** 2
    r = R[:, None] + width[:, None] * w
    ring(M, at(r, h), 0, 1)
    ring(M, at(r - STRAW_THICK * (1 - w), h - STRAW_THICK), 0, -1)
    tr, th = tube_rows(r[:, -1], h[:, -1] - STRAW_THICK / 2, 0.0034)
    ring(M, at(tr, th), 0, 1)
    # ribbon, its hem rolled in, and two tails lying on the brim at the back left
    v = np.array([0, 0.03, 0.10, 0.5, 0.90, 0.97, 1.0])
    lift = np.array([0, 0.0016, 0.0022, 0.0027, 0.0022, 0.0016, 0])
    hb = RIBBON[0] + (RIBBON[1] - RIBBON[0]) * v
    P = at(R[:, None] * np.interp(hb, prof[:, 1], prof[:, 0]) + lift, np.repeat(hb[None], len(a), 0))
    nu, nv = P.shape[:2]
    N = np.repeat(rad[:, None], nv, 1)
    M.grid(P, 1, N, np.dstack([np.repeat(np.linspace(0, 12, nu)[:, None], nv, 1), np.repeat(v[None], nu, 0)]), turn=12.0, closed=True)
    a0 = 2.35

    def brim_at(az, out):
        i = np.interp(az, a, np.arange(len(a)))
        k = int(i)
        f = np.clip(out / width[k], 0, 1)
        return R[k] + out, -0.004 - BRIM_DROOP * f ** 1.6 + wave[k] * f ** 2

    for turn_, length in ((-0.16, 0.074), (0.20, 0.062)):
        rows = np.linspace(0, 1, 9)
        G = np.zeros((9, 5, 3))
        for i, q in enumerate(rows):
            half = 0.0075 + 0.0055 * q
            for j, s in enumerate(np.linspace(-1, 1, 5)):
                notch = 0.010 * abs(s) * (q == 1)            # swallow tail
                out = 0.004 + length * q + notch
                az = a0 + turn_ * q ** 0.7 + s * half / (0.11 + out)
                br, bh = brim_at(az, out)
                G[i, j] = sm.radial(np.array(az)) * br + np.array([0, 0, bh + 0.0022 + 0.010 * (1 - q) ** 4 + 0.0025 * math.sin(q * 9) * (1 - q)])
        U = np.dstack([np.repeat(rows[:, None] * 1.4, 5, 1), np.repeat(np.linspace(0, 1, 5)[None], 9, 0)])
        up = np.broadcast_to([0, 0, 1.0], G.shape)
        M.grid(G, 1, up, U)
        M.grid(G - [0, 0, 0.0012], 1, -up, U)
    i = int(np.interp(a0, a, np.arange(len(a))))               # the knot
    t, g = np.meshgrid(np.linspace(0, math.pi, 9), np.linspace(0, TAU, 13), indexing="ij")
    c = rad[i] * (R[i] + 0.004) + np.array([0, 0, 0.013])
    side = np.array([-rad[i][1], rad[i][0], 0])
    n = np.sin(t)[..., None] * (np.cos(g)[..., None] * rad[i] + np.sin(g)[..., None] * side) + np.cos(t)[..., None] * np.array([0, 0, 1.0])
    P = c + np.sin(t)[..., None] * (np.cos(g)[..., None] * rad[i] * 0.0075 + np.sin(g)[..., None] * side * 0.0095) + np.cos(t)[..., None] * np.array([0, 0, 0.0125])
    M.grid(P, 1, n, np.dstack([g / TAU * 0.6, t / math.pi]))


def knit(M, head, a, R):
    rad = sm.radial(a)
    prof = curve(CAP_CROWN, 30)

    def crown(off):
        h = prof[:, 1]
        k = np.clip((h - 0.040) / 0.105, 0, 1)
        fold = 0.0035 * np.sin(math.pi * np.clip(prof[:, 0], 0, 1)) * np.sin(7 * a + 1.0)[:, None]      # the slack gathers
        fold = fold + 0.0030 * np.sin(5 * a)[:, None] * k * (1 - k) * 4 * prof[:, 0]
        r = np.maximum(R[:, None] * prof[:, 0] + fold - off, 0.0008)
        P = rad[:, None] * r[..., None] + np.array([0, 0, 1.0]) * (h - off * (1 - np.clip(prof[:, 0], 0, 1)))[..., None]
        P[..., 1] += CAP_LEAN * k ** 2
        P[..., 2] -= 0.35 * CAP_LEAN * k ** 2 * np.clip(P[..., 1] / 0.10, -0.2, 1)
        return P

    ring(M, crown(0.0), 0, 1)
    ring(M, crown(CAP_THICK), 0, -1)
    lo, hi, out = CUFF                                            # the turned-up cuff: a soft closed roll
    b = np.linspace(-math.pi, math.pi, CUFF_RIBS * 4 + 1)
    B, rad = np.interp(b, a, R), sm.radial(b)
    g = np.linspace(0, TAU, 13)
    ch, half = (lo + hi) / 2, (hi - lo) / 2
    x, z = np.cos(g), np.sin(g)
    z = np.sign(z) * np.abs(z) ** 0.55
    thick = (out + CAP_THICK) / 2
    rib = 0.0013 * np.cos(CUFF_RIBS * b)[:, None] * np.clip(x, 0, 1)
    r = B[:, None] + (out - CAP_THICK) / 2 + thick * x + rib
    low = CUFF_BACK * (1 - np.cos(b)) / 2
    h = np.repeat((ch + half * z)[None], len(b), 0) - low[:, None] * (1 - z) / 2
    ring(M, rad[:, None] * r[..., None] + np.array([0, 0, 1.0]) * h[..., None], 0, 1)


def material(name, tint=None):
    key = "decor_sombrero_cinta" if tint else name
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree
    b = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")

    def tex(part, data):
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(os.path.join(TEX, key + "_%s.png" % part))
        if data:
            t.image.colorspace_settings.name = "Non-Color"
        mp, uv = nt.nodes.new("ShaderNodeMapping"), nt.nodes.new("ShaderNodeUVMap")
        k = 1.0 if tint else REP
        mp.inputs["Scale"].default_value = (k, k, 1)
        nt.links.new(uv.outputs[0], mp.inputs[0])
        nt.links.new(mp.outputs[0], t.inputs[0])
        return t.outputs[0]

    col = tex("base", False)
    if tint:
        mix = nt.nodes.new("ShaderNodeVectorMath")
        mix.operation = "MULTIPLY"
        mix.inputs[1].default_value = tint
        nt.links.new(col, mix.inputs[0])
        col = mix.outputs[0]
    nt.links.new(col, b.inputs["Base Color"])
    b.inputs["Roughness"].default_value = 0.8
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nt.links.new(tex("nor", True), nm.inputs["Color"])
    nt.links.new(nm.outputs[0], b.inputs["Normal"])
    return m


def build(kind, sex, rig, head):
    a = np.linspace(-math.pi, math.pi, 73)
    R = head.R(a) + (0.0 if kind == "sombrero_paja" else -0.004)          # the knit hugs the head closer than felt
    R[-1] = R[0]
    M = sm.Mesh()
    (straw if kind == "sombrero_paja" else knit)(M, head, a, R)
    V, N, U = head.to_world(np.vstack(M.V)), np.vstack(M.N) @ head.X.T, np.vstack(M.U)
    name = kind + "_" + sex
    me = bpy.data.meshes.new(name)
    me.from_pydata([tuple(p) for p in V], [], M.F)
    me.materials.append(material(kind))
    if kind == "sombrero_paja":
        me.materials.append(material("sombrero_cinta_paja", (0.75, 0.16, 0.12)))
    me.polygons.foreach_set("material_index", M.M)
    me.polygons.foreach_set("use_smooth", [True] * len(M.F))
    per = np.concatenate(M.X)
    uv = me.uv_layers.new(name="UVMap").data
    for p in me.polygons:                 # closed grids: the face over the turn takes the far side's U + one turn
        ids = [me.loops[l].vertex_index for l in p.loop_indices]
        top = max(U[i][0] for i in ids)
        for l, i in zip(p.loop_indices, ids):
            uv[l].uv = (U[i][0] + (per[i] if per[i] > 0 and top - U[i][0] > per[i] / 2 else 0), U[i][1])
    me.normals_split_custom_set([tuple(N[l.vertex_index]) for l in me.loops])
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.vertex_groups.new(name="Head").add(range(len(me.vertices)), 1.0, "REPLACE")
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    me.calc_loop_triangles()
    bvh = sm.hat_tree(ob)
    least = 9.0                            # room between the skin (every face key) and the crown
    for h in (0.0, 0.02, 0.04, 0.06, 0.08):
        for az in np.linspace(-math.pi, math.pi, 24, endpoint=False):
            d = head.X @ sm.radial(az)
            o = head.C + head.X @ np.array([0, 0, h])
            hit = bvh.ray_cast(sm.Vector(o), sm.Vector(d), 0.4)
            if hit[0] is not None:
                least = min(least, hit[3] - head.ray(az, h))
    print("%s: %d triangulos, holgura minima sobre la piel %.1f mm" % (name, len(me.loop_triangles), least * 1000))
    assert least > 0.001, "the skull comes through the hat"
    return ob


class Shape:
    """What sombrero_mago's hair rule asks of a hat: the sheets only; Unity measures the mesh itself."""

    def __init__(self, head, kind):
        self.R = lambda a: head.R(a) - (0.0 if kind == "sombrero_paja" else 0.004)
        self.p = np.array(STRAW_CROWN if kind == "sombrero_paja" else CAP_CROWN)
        self.straw = kind == "sombrero_paja"

    def t_of(self, h):
        return np.asarray(h, float)

    def prof(self, h):
        return np.interp(h, self.p[:, 1], self.p[:, 0])

    def width(self, a):
        return np.full(np.shape(a), BRIM if self.straw else 0.008)

    def under(self, a, r):
        if not self.straw:
            return np.full(np.shape(r), CUFF[0])
        f = np.clip((r - self.R(a)) / BRIM, 0, 1)
        return -0.004 - STRAW_THICK - BRIM_DROOP * f ** 1.6 - BRIM_WAVE * f ** 2


def main(args):
    sex = "m" if "m" in args else "f"
    if sex == "m":
        sm.am.tb.use_male()
    body, rig = pg.open_sex(sex)
    head = sm.Head(body, rig)
    hats = {k: build(k, sex, rig, head) for k in ("sombrero_paja", "sombrero_gorro")}
    if "export" in args:
        k = next(k for k in hats if k in args)       # one a run: exporting turns the rig, a second hat came out askew
        for ob in [hats.pop(k)]:
            fbx = os.path.join(ap.OUT, ob.name + ".fbx")
            gc.export(rig, [ob], fbx)
            shutil.copyfile(fbx, os.path.join(RES, ob.name + ".fbx"))
            print("exportado", ob.name)
        return
    sm.dress(body, sex)
    shot = sm.shooter(rig, sex, None, 600)
    for k, ob in hats.items():
        for o in hats.values():
            o.hide_render = o != ob
        w = sm.Wig(body, rig, sm.MAIN[sex])
        w.wear(ob, Shape(head, k), head)
        for n, rz, el in (("f", 0, 0), ("q", -35, 8), ("p", -90, 0), ("e", 145, 12)):
            shot("civil_%s_%s" % (k, n), "abajo", rz, 0.93, 0.36, el)
        w.remove()


main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
