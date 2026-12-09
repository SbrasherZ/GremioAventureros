"""Heavy breastplate from scratch, procedural (third take; armadura_peto.py and armadura_peto_mcp.py
copy the skin, this one does not).

    blender --background --factory-startup --python armadura_peto_placas.py

The torso is measured with rays from its axis (width, front and back depth per height). Every plate
is then a clean grid on a parametric section: a superellipse (boxiness) scaled to cover the body,
with a straight keel ridge on the front. Plate outlines (neckline, armholes, V cuts) are curves in
(angle, height), so edge loops follow the edges instead of being bisected. A gorget with a flange
sits over the top of the plates, so collar, chest and back read as one armour. STYLE holds every
shape choice; variant(seed) jitters it for procedural variety.
Out: salida/Armaduras/peto_placas_m.blend/.fbx, docs/galeria/personajes/peto_placas.png and
peto_placas_variantes.png.
"""
import math
import os
import random
import shutil
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import comun  # noqa: E402
import armadura_peto as pa  # noqa: E402  (infrastructure only: weights, shape keys, toon, outline, poke)
import armadura_peto_mcp as pm  # noqa: E402  (rolled rims, sharp edges, Poly Haven overlay)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

NAME = "peto_placas_m"
SHEET = os.path.join(pg.GAL, "peto_placas.png")
SHEET_VAR = os.path.join(pg.GAL, "peto_placas_variantes.png")

# ------------------------------------------------------------------ body measuring (metres)
AXIS = (0.0, 0.04)          # torso axis (x, y); front is -Y
NECK_AXIS = (0.0, 0.05)
Z_RANGE = (0.98, 1.50)
DZ = 0.02
ARMPIT = 1.36               # above this the width is held (rays there hit the arms)
RAYS = 72

# ------------------------------------------------------------------ style (one armour design)
STYLE = dict(
    boxy=2.6,               # superellipse exponent: 2 = round, higher = boxier
    ease=0.010,             # gap skin to plate (the shirt fits in it)
    chest=0.0,              # extra front bulk (armour reads broader than the body)
    keel="simple", ridge=0.014,                  # keel lines (KEELS) and their height
    escote="U",                                  # gorget flange front edge (ESCOTES); the plates tuck under it
    armhole=(1.335, 0.95, 1.72),                 # z at side, angle where it starts, side seam angle (rad)
    breast_v=(1.205, 1.265),                     # breastplate V bottom: z centre, z side
    lames=3, waist=1.045, tuck=0.022,            # belly lames down to the waist, overlap
    back=(1.465, 1.45, 1.10, 1.03),              # back: neck z, shoulder z, bottom z, lame bottom z
    flange=(1.405, 1.475, 1.44, 0.70),            # gorget flange bottom z: front, side, back; shoulder taper
    collar=(1.525, 1.56, 0.074, 1.50),           # gorget top z front, back, radius, flange start z
    pec=(0.008, 1.32, 0.07),                     # chest swell over the belly: amount, z, half height
    shoulder=3.0,                                # width lost per metre above the armpit (hugs the trapezius)
    thick=0.008,
    push=dict(pecho=0.005, espaldar=0.004, lama=0.005, gola=0.02),
)
NU = dict(pecho=48, lama=40, espaldar=44, gola=48)       # columns per plate
NV = dict(pecho=16, lama=3, espaldar=18, espaldar_lama=3)
GORGET_RINGS = 8
# keel lines on the chest as polylines in (x, z); tent half width w, height scale amp
KEELS = {
    "ninguno": dict(lines=[], w=0.1, amp=0.0),
    "simple": dict(lines=[[(0, 0.9), (0, 1.6)]], w=0.10, amp=1.0),
    "doble": dict(lines=[[(-0.04, 0.9), (-0.04, 1.6)], [(0.04, 0.9), (0.04, 1.6)]], w=0.035, amp=0.5),
    "flecha": dict(lines=[[(0, 0.9), (0, 1.31), (0.10, 1.47)], [(0, 1.31), (-0.10, 1.47)]], w=0.06, amp=0.7),
    "cruz": dict(lines=[[(0, 0.9), (0, 1.6)], [(-0.10, 1.355), (0.10, 1.355)]], w=0.06, amp=0.7),
}
ESCOTES = ("U", "V", "recto", "ondas")
ESCOTE_V = (0.06, 1.0)      # V: depth below the U centre, half width (rad)
ESCOTE_RECTO = 0.6          # straight edge half width (rad)
ESCOTE_ONDAS = (0.024, 8)   # scallop depth, cosine frequency per radian
OVERLAP = 0.012             # plates reach this far up under the gorget flange
TRIM = (0.012, 0.0025, 0.001, 0.006)   # keel trim strip: width, thickness, lift, sample step
FLANGE_SAG = 0.2            # 0 = flat shelf from the collar, 0.5 = straight cone
RIVET_R = 0.0055
STRAP = (0.010, 0.07, 0.03)   # thickness, length, height
STRAP_Z = (1.27, 1.16)
# PBR on world-scale UVs (one UV unit = one metre), from Poly Haven maps (CC0, descargas/polyhaven):
# col sRGB, metal, rough = roughness range the Poly Haven rough map is stretched over, src = Poly Haven
# set (its _rough and _nor_gl maps), alb = use its albedo instead of the inverted rough map as the colour
# overlay, mix = overlay strength, rep = repeats per metre (Unity: material tiling), nor = normal
# strength (Unity: normal scale), emit = own colour as emission (steel none: it shines by reflection)
SOFT = {"acero": dict(col=(0.62, 0.64, 0.68), metal=1.0, rough=(0.30, 0.58), src="blue_metal_plate", alb=False,
                      mix=0.15, rep=2.0, nor=0.5, emit=0.0),
        "acero_borde": dict(col=(0.80, 0.82, 0.86), metal=1.0, rough=(0.18, 0.38), src="blue_metal_plate",
                            alb=False, mix=0.15, rep=2.0, nor=0.2, emit=0.0),
        "cuero": dict(col=(0.40, 0.25, 0.14), metal=0.0, rough=(0.45, 0.80), src="brown_leather", alb=True,
                      mix=0.6, rep=3.0, nor=0.6, emit=0.1)}
MAPS = os.path.join(ap.OUT, "texturas")     # Unity-ready maps: <mat>_base (sRGB), <mat>_ms (metal, smoothness in A), <mat>_nor (OpenGL)
HDRI = os.path.join(pm.TEX_DIR, "cobblestone_parish_road_1k.hdr")   # review sheets: lights and reflects
HDRI_K = 1.3                # HDRI strength
LAMP_DIM = 0.45             # key and fill lamps scaled by this under the HDRI (else the skin burns)
UV_ANGLE = 60.0             # smart-project island angle (degrees)


class Torso:
    """Smoothed per-height section of the torso, in superellipse form, covering the skin."""

    def __init__(self, body_obj, st):
        self.st = st
        dg = bpy.context.evaluated_depsgraph_get()
        be = body_obj.evaluated_get(dg)
        self.be = be
        self.zs = np.arange(Z_RANGE[0], Z_RANGE[1] + 1e-9, DZ)
        W, F, B = [], [], []
        for z in self.zs:
            zz = min(z, ARMPIT)
            pts = [self._hit(t, zz) for t in self._dirs()]
            W.append(max(abs(p.x - AXIS[0]) for p in pts) * max(0.6, 1 - st["shoulder"] * max(0.0, z - ARMPIT)))
            F.append(max(AXIS[1] - p.y for p in pts))
            B.append(max(p.y - AXIS[1] for p in pts))
        k = np.array([1, 2, 3, 2, 1]) / 9.0
        sm = lambda a: np.convolve(np.pad(a, 2, mode="edge"), k, mode="valid")  # noqa: E731
        self.W, self.F, self.B = sm(np.array(W)), sm(np.array(F)) + st["chest"], sm(np.array(B))
        a, zp, wz = st["pec"]
        self.F = self.F + a * np.exp(-((self.zs - zp) / wz) ** 2)
        self.s = np.ones_like(self.zs)
        for i, z in enumerate(self.zs):        # scale so the section covers the skin everywhere
            need = 1.0
            for t in self._dirs():
                if z > ARMPIT - 0.02 and abs(math.sin(t)) > 0.6:
                    continue                   # those rays hit the arms
                p = self.point(t, z, 0.0, ease=0.0, ridge=False)
                d = (p - Vector((AXIS[0], AXIS[1], z)))
                ok, loc, _, _ = be.ray_cast(Vector((AXIS[0], AXIS[1], z)), d.normalized(), distance=0.5)
                if ok and z <= ARMPIT + 0.06:
                    need = max(need, (loc - Vector((AXIS[0], AXIS[1], z))).length / d.length)
            self.s[i] = need
        self.s = sm(self.s)

    @staticmethod
    def _dirs():
        return [2 * math.pi * k / RAYS for k in range(RAYS)]

    def _hit(self, t, z):
        o = Vector((AXIS[0], AXIS[1], z))
        ok, loc, _, _ = self.be.ray_cast(o, Vector((math.sin(t), -math.cos(t), 0)), distance=0.5)
        return loc if ok else o

    def point(self, t, z, push, ease=None, ridge=True):
        st = self.st
        W, F, B = (float(np.interp(z, self.zs, a)) for a in (self.W, self.F, self.B))
        sc = float(np.interp(z, self.zs, self.s))
        e = 2.0 / st["boxy"]
        sn, cs = math.sin(t), math.cos(t)
        x = W * math.copysign(abs(sn) ** e, sn) * sc
        y = -(F if cs >= 0 else B) * math.copysign(abs(cs) ** e, cs) * sc
        r = math.hypot(x, y)
        k = (r + (st["ease"] if ease is None else ease) + push) / r
        x, y = x * k, y * k
        if ridge and cs > 0:
            y -= st["ridge"] * keel_height(AXIS[0] + x, z, st["keel"])
        return Vector((AXIS[0] + x, AXIS[1] + y, z))


def seg_dist(px, pz, a, b):
    ax, az = a
    dx, dz = b[0] - ax, b[1] - az
    u = max(0.0, min(1.0, ((px - ax) * dx + (pz - az) * dz) / (dx * dx + dz * dz)))
    return math.hypot(px - ax - u * dx, pz - az - u * dz)


def keel_height(x, z, kind):
    """0..amp tent over the distance to the nearest keel line: straight flanks, crisp crest."""
    k = KEELS[kind]
    d = min((seg_dist(x, z, a, b) for ln in k["lines"] for a, b in zip(ln, ln[1:])), default=1e9)
    return k["amp"] * max(0.0, 1.0 - d / k["w"])


# ------------------------------------------------------------------ outlines in (angle, height)

def escote(st):
    """Bottom edge of the gorget flange, as z for each torso angle t: the visible neckline."""
    zf, zsd, zb, _ = st["flange"]
    kind = st["escote"]

    def f(t):
        cs = math.cos(t)
        front, back = max(0.0, cs), max(0.0, -cs)
        base = zf * front + zb * back + zsd * (1 - front - back)
        if cs <= 0:
            return base
        a = abs(math.atan2(math.sin(t), cs))
        if kind == "V":
            d, hw = ESCOTE_V
            return min(base, zsd - (zsd - zf + d) * max(0.0, 1 - a / hw))
        if kind == "recto":
            return zf + (zsd - zf) * min(1.0, max(0.0, (a - ESCOTE_RECTO) / (math.pi / 2 - ESCOTE_RECTO)))
        if kind == "ondas":
            d, n = ESCOTE_ONDAS
            return base - d * front * (0.5 + 0.5 * math.cos(n * a))
        return base
    return f

def vee(zc, zs, ts):
    return lambda t: zc + (zs - zc) * min(1.0, abs(t) / ts)


def neckline(edge, za, ta, ts):
    """Plate top: tucked OVERLAP under the flange edge up to angle ta, then a scooped armhole down
    to za at the side seam (t measured from the plate centre)."""
    def f(t):
        a = abs(t)
        top = edge(min(a, ta)) + OVERLAP
        if a <= ta:
            return top
        return top - (top - za) * math.sin(0.5 * math.pi * min(1.0, (a - ta) / (ts - ta)))
    return f


def grid(T, t0, t1, nu, zb, zt, nv, push, ridge=True):
    """Plate surface as a quad grid; returns bmesh and the verts of its two end columns."""
    bm = bmesh.new()
    cols = []
    ts = [t0 + (t1 - t0) * i / nu for i in range(nu + 1)]
    for t in ts:
        lo, hi = zb(t), zt(t)
        cols.append([bm.verts.new(T.point(t, lo + (hi - lo) * j / nv, push, ridge=ridge))
                     for j in range(nv + 1)])
    for a, b in zip(cols, cols[1:]):
        for j in range(nv):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm, set(cols[0]) | set(cols[-1])


def roll_except(bm, skip, top_tucked=False):
    """Rolled rim on every open edge except the side seams (skip verts) and tucked lame tops."""
    zs = [v.co.z for v in bm.verts]
    zmid = (min(zs) + max(zs)) / 2
    keep = [e for e in bm.edges if e.is_boundary and not (e.verts[0] in skip and e.verts[1] in skip)
            and not (top_tucked and (e.verts[0].co.z + e.verts[1].co.z) / 2 > zmid)]
    pm_roll_edges(bm, keep)


def pm_roll_edges(bm, edges):
    bm.normal_update()
    out, nrm = {}, {}
    for e in edges:
        c = e.link_faces[0].calc_center_median()
        for v in e.verts:
            t = v.co - c
            t -= v.normal * t.dot(v.normal)
            out[v] = out.get(v, Vector()) + t.normalized()
            nrm[v] = v.normal.copy()
    r = bmesh.ops.extrude_edge_only(bm, edges=edges)
    for x in r["geom"]:
        if isinstance(x, bmesh.types.BMVert):
            ov = next(e.other_vert(x) for e in x.link_edges if e.other_vert(x) in out)
            x.co = ov.co + nrm[ov] * pm.ROLL[0] + out[ov].normalized() * pm.ROLL[1]
        elif isinstance(x, bmesh.types.BMFace):
            x.material_index = 1


def gorget(T, st):
    """Collar plus a flange that drapes over the top of the chest, shoulders and back plates."""
    taper = st["flange"][3]
    edge = escote(st)
    ztf, ztb, rc, z0 = st["collar"]
    n = NU["gola"]
    bm = bmesh.new()
    rings = []
    for k in range(n):
        t = 2 * math.pi * k / n
        sn, cs = math.sin(t), math.cos(t)
        front = max(0.0, cs)
        back = max(0.0, -cs)
        top = Vector((NECK_AXIS[0] + rc * sn, NECK_AXIS[1] - rc * cs, ztf * front + ztb * (1 - front)))
        p0 = Vector((top.x, top.y, z0))
        p2 = T.point(t, edge(t), st["push"]["gola"], ridge=True)
        p2.x = AXIS[0] + (p2.x - AXIS[0]) * (taper + (1 - taper) * (front + back))
        p1 = p0.lerp(p2, 0.45)
        p1.z = z0 - FLANGE_SAG * (z0 - p2.z)     # control above the straight line: a convex dome
        col = [top]
        for j in range(GORGET_RINGS + 1):
            u = j / GORGET_RINGS
            col.append(p0 * (1 - u) ** 2 + p1 * 2 * u * (1 - u) + p2 * u * u)
        rings.append([bm.verts.new(c) for c in col])
    for k in range(n):
        a, b = rings[k], rings[(k + 1) % n]
        for j in range(len(a) - 1):
            bm.faces.new((a[j], b[j], b[j + 1], a[j + 1]))
    return bm


def outward(bm, centre):
    bm.normal_update()
    f = max(bm.faces, key=lambda f: f.calc_area())
    if f.normal.dot(f.calc_center_median() - centre) < 0:
        for f in bm.faces:
            f.normal_flip()
        bm.normal_update()


# ------------------------------------------------------------------ assembly

def plates(T, st):
    """(name, bmesh, side-seam verts, tucked top) for every plate."""
    p = st["push"]
    za, ta, ts = st["armhole"]
    edge = escote(st)
    out = []
    top = neckline(edge, za, ta, ts)
    bot = vee(st["breast_v"][0], st["breast_v"][1], ts)
    bm, seam = grid(T, -ts, ts, NU["pecho"], bot, top, NV["pecho"], p["pecho"])
    out.append(("pecho", bm, seam, False))
    zc, zs = st["breast_v"]
    h = (zc - st["waist"]) / st["lames"]
    for i in range(st["lames"]):
        hi = vee(zc + st["tuck"], zs + st["tuck"], ts)
        lo = vee(zc - h, zs - h, ts)
        push = p["lama"] * (1 - i / max(1, st["lames"]))
        bm, seam = grid(T, -ts, ts, NU["lama"], lo, hi, NV["lama"], push)
        out.append(("lama%d" % i, bm, seam, True))
        zc, zs = zc - h, zs - h
    bzn, bzsh, bbot, blame = st["back"]
    tb = math.pi - (ts - 0.35)           # back plate reaches under the front plate's sides
    bt = neckline(lambda a: edge(math.pi - a), za, ta, ts)
    back_top = lambda t: bt(math.pi - abs(t))  # noqa: E731
    bm, seam = grid(T, tb, 2 * math.pi - tb, NU["espaldar"], lambda t: bbot, back_top,
                    NV["espaldar"], p["espaldar"], ridge=False)
    out.append(("espaldar", bm, seam, False))
    bm, seam = grid(T, tb, 2 * math.pi - tb, NU["espaldar"], lambda t: blame,
                    lambda t: bbot + st["tuck"], NV["espaldar_lama"], 0.0, ridge=False)
    out.append(("espaldar_lama", bm, seam, True))
    return out


def to_object(bm, name, mats):
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    for m in mats:
        me.materials.append(m)
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    return ob


def harden(ob, thick):
    sol = ob.modifiers.new("solid", "SOLIDIFY")
    sol.thickness, sol.offset, sol.use_rim = thick, 1.0, True
    sol.material_offset_rim = 1
    with bpy.context.temp_override(object=ob, active_object=ob, selected_objects=[ob]):
        bpy.ops.object.modifier_apply(modifier=sol.name)
    for f in ob.data.polygons:
        f.material_index = min(f.material_index, 1)


def keel_trims(plate, st, mats):
    """Light steel strips laid on the keel lines of the breastplate (rays from the front)."""
    w, th, lift, step = TRIM
    bm = bmesh.new()
    for ln in KEELS[st["keel"]]["lines"]:
        pts = []
        for a, b in zip(ln, ln[1:]):
            n = max(1, int(math.hypot(b[0] - a[0], b[1] - a[1]) / step))
            pts += [(a[0] + (b[0] - a[0]) * i / n, a[1] + (b[1] - a[1]) * i / n) for i in range(n)]
        pts.append(ln[-1])
        runs, run = [], []
        for i, (x, z) in enumerate(pts):
            a, b = pts[max(i - 1, 0)], pts[min(i + 1, len(pts) - 1)]
            dx, dz = b[0] - a[0], b[1] - a[1]
            k = (w / 2) / math.hypot(dx, dz)
            row = []
            for o in (-1, 0, 1):          # three rays across: the strip folds over the keel crest
                ok, loc, nrm, _ = plate.ray_cast(Vector((x - o * dz * k, -1, z + o * dx * k)), Vector((0, 1, 0)))
                if not ok or nrm.y > -0.3:       # missed, or hit a rim turned away from the front
                    break
                row.append(loc + nrm * lift)
            if len(row) == 3:
                run.append(row)
            elif run:
                runs.append(run)
                run = []
        runs.append(run)
        for run in (r for r in runs if len(r) > 2):
            prev = None
            for row in run:
                cur = [bm.verts.new(c) for c in row]
                if prev:
                    for j in range(2):
                        bm.faces.new((prev[j], prev[j + 1], cur[j + 1], cur[j])).material_index = 1
                prev = cur
    bm.normal_update()
    for f in bm.faces:                 # winding depends on the line's direction: face the front
        if f.normal.y > 0:
            f.normal_flip()
    ob = to_object(bm, "nervios", mats)
    if ob.data.polygons:
        harden(ob, th)
    return ob


def details(target, mats, st):
    """Rivets at the lame ends and on the chest, leather straps over the side seams."""
    bm = bmesh.new()
    zc, zs = st["breast_v"]
    h = (zc - st["waist"]) / st["lames"]
    spots = [(0.075, 1.40), (0.105, zs - 0.02)] + [(0.115, zs - h * (i + 0.5)) for i in range(st["lames"])]
    for x, z in spots:
        for s in (1, -1):
            ok, loc, nrm, _ = target.ray_cast(Vector((s * x, -1, z)), Vector((0, 1, 0)))
            if not ok:
                continue
            r = bmesh.ops.create_icosphere(bm, subdivisions=1, radius=RIVET_R)
            q = nrm.to_track_quat("Z", "Y")
            for v in r["verts"]:
                v.co = q @ Vector((v.co.x, v.co.y, v.co.z * 0.6)) + loc
            for f in {f for v in r["verts"] for f in v.link_faces}:
                f.material_index = 1
    for z in STRAP_Z:
        for s in (1, -1):
            ok, loc, nrm, _ = target.ray_cast(Vector((s, AXIS[1], z)), Vector((-s, 0, 0)))
            if ok:
                pa.add_box(bm, loc + nrm * STRAP[0] / 2, STRAP, 2, nrm)
                pa.add_box(bm, loc + nrm * (STRAP[0] * 1.5) + Vector((0, -0.012, 0)), (0.006, 0.02, 0.036), 1, nrm)
    return to_object(bm, "detalles", mats)


def _pixels(fname, color):
    im = bpy.data.images.load(os.path.join(pm.TEX_DIR, fname), check_existing=True)
    im.colorspace_settings.name = "sRGB" if color else "Non-Color"
    a = np.empty(len(im.pixels), np.float32)
    im.pixels.foreach_get(a)
    return a.reshape(im.size[1], im.size[0], 4), im.size


def _save(a, size, path, color):
    im = bpy.data.images.new(os.path.basename(path), size[0], size[1], alpha=not color)
    im.colorspace_settings.name = "sRGB" if color else "Non-Color"
    im.alpha_mode = "STRAIGHT"
    im.pixels.foreach_set(np.ascontiguousarray(a, np.float32).ravel())
    im.filepath_raw, im.file_format = path, "PNG"
    im.save()
    bpy.data.images.remove(im)


def _res(src):
    """2k maps where they were downloaded (author 2026-11-27: belt and cloth at 2k), else the 1k set."""
    return "2k" if os.path.exists(os.path.join(pm.TEX_DIR, "%s_rough_2k.jpg" % src)) else "1k"


def _highpass(a, frac):
    """a (h, w[, c]) minus its gaussian blur of sigma frac x width, through the FFT: the maps tile, so the wrap is right.
    Takes out the scan's patches a few cm wide (on a leather cup they read as a bump) and keeps the pores."""
    h, w = a.shape[:2]
    fy, fx = np.fft.fftfreq(h)[:, None], np.fft.fftfreq(w)[None, :]
    g = np.exp(-2 * (np.pi * frac * w) ** 2 * (fx ** 2 + fy ** 2))
    if a.ndim == 3:
        g = g[..., None]
    low = np.real(np.fft.ifft2(np.fft.fft2(a, axes=(0, 1)) * g, axes=(0, 1)))
    return a - low + a.mean(axis=(0, 1))


def unity_maps(name, s):
    """Bake the material's look into tiling maps URP Lit reads as they are: base colour (the colour
    overlaid with the scan, done in linear like the shader did), metallic + smoothness in alpha, and
    the OpenGL normal map. Blender renders from these same files, so the sheets show what Unity gets."""
    os.makedirs(MAPS, exist_ok=True)
    out = {k: os.path.join(MAPS, "%s_%s.png" % (name, k)) for k in ("base", "ms", "nor")}
    rough, size = _pixels("%s_rough_%s.jpg" % (s["src"], _res(s["src"])), False)
    flat = s.get("flat")    # sigma (x width) of the patches taken out of every map; None keeps the scan as it is
    if flat:
        rough = np.clip(_highpass(rough, flat), 0, 1)
    r = s["rough"][0] + (s["rough"][1] - s["rough"][0]) * rough[..., 0]
    A = np.array([comun.srgb_to_linear(c) for c in s["col"]], np.float32)
    if s.get("grain"):      # the scan's detail round mid grey, x grain: the colour stays and the weave or pores read
        g = (_pixels("%s_albedo_%s.jpg" % (s["src"], _res(s["src"])), True)[0][..., :3].mean(2) if s["alb"]
             else rough[..., 0])
        if flat:
            g = _highpass(g, flat)
        B = np.repeat(np.clip(0.5 + (g - g.mean()) * s["grain"], 0, 1)[..., None], 3, axis=2)
    elif s["alb"]:
        alb, _ = _pixels("%s_albedo_%s.jpg" % (s["src"], _res(s["src"])), True)
        B = np.where(alb[..., :3] <= 0.04045, alb[..., :3] / 12.92, ((alb[..., :3] + 0.055) / 1.055) ** 2.4)
    else:     # scratches: glossy streaks lighten the steel a little
        B = np.repeat(1.0 - rough[..., :1], 3, axis=2)
    ov = np.where(A < 0.5, 2 * A * B, 1 - 2 * (1 - A) * (1 - B))
    lin = np.clip(A + s["mix"] * (ov - A), 0, 1)
    srgb = np.where(lin <= 0.0031308, lin * 12.92, 1.055 * lin ** (1 / 2.4) - 0.055)
    _save(np.dstack([srgb, np.ones(r.shape)]), size, out["base"], True)
    _save(np.dstack([np.full(r.shape, s["metal"])] * 3 + [1.0 - r]), size, out["ms"], False)
    if flat:
        n = _pixels("%s_nor_gl_%s.jpg" % (s["src"], _res(s["src"])), False)[0][..., :3] * 2 - 1
        xy = _highpass(n[..., :2], flat)
        xy -= xy.mean(axis=(0, 1))
        z = np.sqrt(np.clip(1 - (xy ** 2).sum(2), 0.05, 1))
        _save(np.dstack([xy * 0.5 + 0.5, z * 0.5 + 0.5, np.ones(z.shape)]), size, out["nor"], False)
    else:
        shutil.copyfile(os.path.join(pm.TEX_DIR, "%s_nor_gl_%s.jpg" % (s["src"], _res(s["src"]))), out["nor"])
    return out


def pbr_mat(name, s, sheen=0.0):
    """Principled fed only by unity_maps() through UV x rep, so the FBX carries the same look URP Lit
    rebuilds from base, metallic-smoothness and normal maps (tiling = rep, normal scale = nor)."""
    m = bpy.data.materials.get(name)
    if m:
        return m
    maps = s.get("maps") or unity_maps(name, s)     # maps: {base, ms, nor} paths already written (generated maps)
    m = bpy.data.materials.new(name)
    nt = m.node_tree
    L = nt.links.new
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (s["rep"],) * 3
    L(tc.outputs["UV"], mp.inputs["Vector"])
    tex = {}
    for k, path in maps.items():
        t = tex[k] = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(path, check_existing=True)
        t.image.colorspace_settings.name = "sRGB" if k == "base" else "Non-Color"
        t.image.alpha_mode = "CHANNEL_PACKED"
        L(mp.outputs["Vector"], t.inputs["Vector"])
    L(tex["base"].outputs["Color"], bsdf.inputs["Base Color"])
    L(tex["base"].outputs["Color"], bsdf.inputs["Emission Color"])
    inv = nt.nodes.new("ShaderNodeMath")
    inv.operation, inv.inputs[0].default_value = "SUBTRACT", 1.0
    L(tex["ms"].outputs["Alpha"], inv.inputs[1])
    L(inv.outputs[0], bsdf.inputs["Roughness"])
    nm = nt.nodes.new("ShaderNodeNormalMap")
    nm.inputs["Strength"].default_value = s["nor"]
    L(tex["nor"].outputs["Color"], nm.inputs["Color"])
    L(nm.outputs["Normal"], bsdf.inputs["Normal"])
    bsdf.inputs["Metallic"].default_value = s["metal"]
    bsdf.inputs["Emission Strength"].default_value = s["emit"]
    if sheen:
        bsdf.inputs["Sheen Weight"].default_value = sheen
        bsdf.inputs["Sheen Tint"].default_value = (0.5, 0.5, 0.55, 1)
    m.diffuse_color = tuple(comun.srgb_to_linear(c) for c in s["col"]) + (1.0,)
    return m


def soft_mat(name):
    return pbr_mat(name, SOFT[name])


def world_uv(ob):
    """Fresh smart-project UVs scaled so one UV unit is one metre of surface: every plate takes the
    tiling maps at the same size, in Blender and in Unity (UV0 of the FBX)."""
    me = ob.data
    while me.uv_layers:
        me.uv_layers.remove(me.uv_layers[0])
    me.uv_layers.new(name="UVMap")
    for o in bpy.context.selected_objects:      # edit mode takes every selected mesh: a garment still selected
        o.select_set(False)                     # after a join had its UVs (rune bands too) projected again
    bpy.context.view_layer.objects.active = ob
    ob.select_set(True)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.smart_project(angle_limit=math.radians(UV_ANGLE), island_margin=0.0, scale_to_bounds=False)
    bpy.ops.object.mode_set(mode="OBJECT")
    ob.select_set(False)
    uv = me.uv_layers.active.data
    a3 = auv = 0.0
    for p in me.polygons:
        q = [uv[i].uv for i in p.loop_indices]
        auv += abs(sum(q[i].x * q[i - 1].y - q[i - 1].x * q[i].y for i in range(len(q)))) / 2
        a3 += p.area
    k = math.sqrt(a3 / auv)
    for d in uv:
        d.uv = d.uv * k


def review_light():
    """Sheets: the HDRI lights and is reflected (steel needs something to mirror), while the camera
    still sees the flat backdrop; the lamps dim so the skin keeps its old exposure."""
    nt = bpy.context.scene.world.node_tree
    out = next(n for n in nt.nodes if n.type == "OUTPUT_WORLD")
    flat = next(n for n in nt.nodes if n.type == "BACKGROUND")
    env = nt.nodes.new("ShaderNodeTexEnvironment")
    env.image = bpy.data.images.load(HDRI, check_existing=True)
    bg = nt.nodes.new("ShaderNodeBackground")
    bg.inputs["Strength"].default_value = HDRI_K
    nt.links.new(env.outputs["Color"], bg.inputs["Color"])
    lp = nt.nodes.new("ShaderNodeLightPath")
    mx = nt.nodes.new("ShaderNodeMixShader")
    nt.links.new(lp.outputs["Is Camera Ray"], mx.inputs["Fac"])
    nt.links.new(bg.outputs[0], mx.inputs[1])
    nt.links.new(flat.outputs[0], mx.inputs[2])
    nt.links.new(mx.outputs[0], out.inputs["Surface"])
    for lamp in ("sol", "relleno"):
        bpy.data.objects[lamp].data.energy *= LAMP_DIM


def build(body_obj, rig, st=STYLE, name=NAME, keys=True):
    mats = [soft_mat(n) for n in ("acero", "acero_borde", "cuero")]
    T = Torso(body_obj, st)
    objs = []
    for n, bm, seam, tucked in plates(T, st):
        outward(bm, Vector((AXIS[0], AXIS[1], 1.25)))
        roll_except(bm, seam, tucked)
        objs.append(to_object(bm, n, mats))
    bm = gorget(T, st)
    outward(bm, Vector((NECK_AXIS[0], NECK_AXIS[1], 1.40)))
    pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    objs.append(to_object(bm, "gola", mats))
    for ob in objs:
        harden(ob, st["thick"])
    objs.append(keel_trims(objs[0], st, mats))
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    ob = objs[0]
    det = details(ob, mats, st)
    with bpy.context.temp_override(active_object=ob, selected_editable_objects=[ob, det], object=ob):
        bpy.ops.object.join()
    ob.name = ob.data.name = name
    pm.sharpen(ob)
    world_uv(ob)
    pa.skin_from_body(ob, body_obj, rig)
    # the collar top is nearest the head, whose weights are not copied: it was left with none and stayed
    # in place when the hips moved (sitting, crouching). It rides on the neck.
    lone = [v.index for v in ob.data.vertices if sum(g.weight for g in v.groups) < 1e-4]
    ob.vertex_groups["Neck"].add(lone, 1.0, "REPLACE")
    print("%s: %d unweighted verts given to Neck" % (name, len(lone)))
    if keys:
        pa.copy_body_keys(ob, body_obj, rig)
    print("%s: %d verts, %d tris" % (name, len(ob.data.vertices),
          sum(len(p.vertices) - 2 for p in ob.data.polygons)))
    return ob


def variant(seed):
    """A different armour from the same generator: every shape choice jittered within its range."""
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    st = dict(STYLE, push=dict(STYLE["push"]))
    st["boxy"] = j(2.6, 0.6)
    st["chest"] = j(0.002, 0.002)
    st["ridge"] = j(0.014, 0.006)
    st["keel"] = r.choice(sorted(KEELS))
    st["escote"] = r.choice(ESCOTES)
    st["pec"] = (j(0.008, 0.005), j(1.32, 0.03), 0.07)
    st["breast_v"] = (j(1.205, 0.04), j(1.265, 0.03))
    st["lames"] = r.choice((2, 3, 3, 4))
    st["flange"] = (j(1.43, 0.015), 1.475, j(1.44, 0.01), j(0.70, 0.08))
    return st


def sheet(body_obj, rig, ob, path, tiles, worn=True):
    """Same layout as the other breastplate sheets: piece alone, then worn."""
    lines = [pa.outline(ob, pa.OUTLINE[0]), pa.outline(body_obj, pa.OUTLINE[1])]
    for md in lines:
        md.show_viewport = False
    os.makedirs(tiles, exist_ok=True)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    body_obj.hide_render = True
    rows = [[ap.tile(rig, rz, "peto " + lab, os.path.join(tiles, "s%d.png" % i), 1.3, 0.75)
             for i, (lab, rz) in enumerate(views)]]
    body_obj.hide_render = False
    if worn:
        line = []
        for i, (lab, fn, rz) in enumerate([("puesto frente", pg.pose_arms_down, 0),
                                           ("puesto tres cuartos", pg.pose_arms_down, -35),
                                           ("puesto espalda", pg.pose_arms_down, 180),
                                           ("brazos arriba", pg.pose_overhead, -35)]):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            print("poke %-20s body verts through / covered: %d / %d" % ((lab,) + pa.poke(body_obj, ob)))
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), 1.22, 1.25))
        rows.append(line)
        pg.reset_pose(rig)
    pg.stitch(rows, path)
    for md in lines:
        md.id_data.modifiers.remove(md)
    ob.data.materials.pop()


def variants_sheet(body_obj, rig, tiles):
    """Catalogue: the four necklines (front, simple keel), then the keels (three quarters, U neck)."""
    os.makedirs(tiles, exist_ok=True)
    body_obj.hide_render = True
    rows = []
    for key, opts, rz, fixed in (("escote", ESCOTES, 0, dict(keel="simple")),
                                 ("keel", ("simple", "doble", "flecha", "cruz"), -35, dict(escote="U"))):
        row = []
        for o in opts:
            st = dict(STYLE, **fixed)
            st[key] = o
            ob = build(body_obj, rig, st, "var_%s" % o, keys=False)
            line = pa.outline(ob, pa.OUTLINE[0])
            lab = ("escote " if key == "escote" else "nervio ") + o
            row.append(ap.tile(rig, rz, lab, os.path.join(tiles, "%s_%s.png" % (key, o)), 1.3, 0.75))
            ob.modifiers.remove(line)
            bpy.data.objects.remove(ob)
        rows.append(row)
    body_obj.hide_render = False
    pg.stitch(rows, SHEET_VAR)


def main(export=True):
    """export=False: live MCP preview (the FBX export and its re-import need a fresh background Blender)."""
    os.makedirs(ap.OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("m")
    review_light()
    ob = build(body_obj, rig)
    if export:
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    sheet(body_obj, rig, ob, SHEET, os.path.join(ap.OUT, "_tiles_placas"))
    variants_sheet(body_obj, rig, os.path.join(ap.OUT, "_tiles_placas_var"))
    if export:
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        ap.export(rig, [ob], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main()
