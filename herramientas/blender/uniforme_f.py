"""School uniform top for humano_f, the starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md):
VRoid AvatarSample_D's sweater vest with the white shirt's sleeves, collar and placket (one piece: there is no shirt
under the vest in the source), fitted and draped with tela_base (no skirt path). Common.

    blender --background --factory-startup --python uniforme_f.py [-- quick | save nomeasure nosheet | sheetonly]

quick: basis drape only and a four-view look (scratch). Out: salida/Armaduras/uniforme_arriba_f.blend (save),
docs/galeria/personajes/uniforme_arriba_f.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import adornos as ad  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_peto as fp  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402

# "hombre": the boys' uniform of VRoid Sakurada Fumiriya on humano_m (same build: vest, shirt pieces, tie)
MALE = "hombre" in sys.argv
SX = "m" if MALE else "f"
tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "Sakurada Fumiriya.vrm" if MALE else "AvatarSample_D.vrm")
tb.SRC_MAT = "Tops"
tb.NAME = "uniforme_arriba_" + SX
tb.SHEET = os.path.join(pg.GAL, tb.NAME + ".png")
tb.TILES = os.path.join(ap.OUT, "_tiles_uniforme_" + SX)
tb.PUSH_Z = (0.95, 0.99, 1.30, 1.36)     # the vest hangs to the hip: the cut (hull + cenido) reaches its hem
if MALE:
    tb.use_male()     # heights x ZK (neck ratio), no bust chain nor nipple keys
tb.FRAME = (1.12 * tb.ZK, 0.66 * tb.ZK)
BOTTOM = "uniforme_pantalon_m" if MALE else "uniforme_falda_f"     # the uniform's bottom the top goes over or into
# fitted knit: the drape only settles it (tela base session, 2026-11-25). Collision 2 + 2 mm: with tela base's 4 + 4
# the cut (5 mm over the skin) was pushed out of the tight tube and slid 15 cm up the hip cone to the waist
tb.SIM.update(slack=0.0, taut=0.01, dist=0.002, body_out=0.002)
# under the bust the vest is held on its cut (skin + hull bridge + cenido): free from the yoke down it never settled in
# 60 frames (the hem closed 4-5 cm and, with collision, rode 10 cm up the hips); the run settles the bust zone only
HOLD_Z = (1.05 * tb.ZK, 1.12 * tb.ZK)
_drape = tb.drape


def drape(ob, body, X0, pin, keys, sk=tb.SIM):
    return _drape(ob, body, X0, np.maximum(pin, 1 - tb.smoothstep(HOLD_Z[0], HOLD_Z[1], X0[:, 2])), keys, sk)


tb.drape = drape

SHIRT = (0.93, 0.94, 0.95)
ST = dict(tb.ST, skirt=False, tie_faces=4, back_weld=0.03,   # 1.5 cm left a slit low on the back (dark marks)
          cenido=0.45, loose=0.006,   # the rib hem grips the hip under a big bust (photos)
          ease=0.005, folds=0.0005,
          colour=(0.10, 0.11, 0.20), mat="uniforme_chaleco",
          fabric=dict(src="caban", rep=6.0, nor=1.2, mix=0.5),    # wool knit stand-in (no knit map downloaded)
          nipple=0.3)    # hidden: a knit vest over the shirt hides most of it
if MALE:
    ST["cenido"] = 0.15       # straight from the chest (0.45 nipped his waist like a girl's)
tb.ST = ST
# variant "dentro" (author 2026-11-25: "la camisa abajo de la falda para que estire más la tela y no quede muy
# suelto"): the top tucked into the skirt. Cut under the waistband, pulled in under the bust, inside the skirt band.
TUCK = "dentro" in sys.argv
TUCK_ST = dict(cut=1.045, fade=(1.07, 1.11), gap=0.002, cenido=1.2, skin=0.0015)   # cut z (4 cm under the 1.085 band, hidden);
# inside the skirt below fade[0], free over fade[1]; 2 mm under the band; the cut takes in 1.2 m/m under the bust
if TUCK:
    tb.NAME = "uniforme_arriba_dentro_" + SX
    tb.SHEET = os.path.join(pg.GAL, tb.NAME + ".png")
    tb.TILES = os.path.join(ap.OUT, "_tiles_uniforme_dentro_" + SX)
    ST["cenido"] = TUCK_ST["cenido"]
PIECE = "pieza"         # face attribute: 0 vest, 1 shirt (sleeves, collar, placket)

_import = tb.import_source


def import_tagged(rig, back_weld=None):
    """The source tagged per face before the split: its biggest island is the vest, the rest is the shirt."""
    g, P, T = _import(rig, back_weld)
    bm = bmesh.new()
    bm.from_mesh(g.data)
    seen, isl = set(), []
    for f in bm.faces:
        if f in seen:
            continue
        stack, c = [f], []
        seen.add(f)
        while stack:
            h = stack.pop()
            c.append(h.index)
            for e in h.edges:
                for k in e.link_faces:
                    if k not in seen:
                        seen.add(k)
                        stack.append(k)
        isl.append(c)
    bm.free()
    vest = set(max(isl, key=len))
    a = g.data.attributes.new(PIECE, "INT", "FACE")
    a.data.foreach_set("value", [0 if i in vest else 1 for i in range(len(g.data.polygons))])
    print("chaleco %d caras, camisa %d caras (%d islas)" % (len(vest), len(g.data.polygons) - len(vest), len(isl) - 1))
    return g, P, T


tb.import_source = import_tagged


RIB = dict(hem=0.035, neck=0.012, armhole=0.012,    # m of knit rib band from each vest edge (photos: hem 3-4 cm)
           period=0.005, depth=1.0, rep=40.0)        # one rib every 5 mm; normal strength; tiles per metre
RIB_COLOUR = (0.085, 0.095, 0.17)
TIE_ON_Z = 1.46         # humano_m: shirt faces under this (the placket, not the collar) carry the tie
BOW = dict(colour=(0.62, 0.07, 0.09), gap=0.002, near=40, scale=1.0 if MALE else 0.8)   # red bow (photos: red, navy or blue), 2 mm
                                                                       # over the collar; VRoid's read big (anime)
VNECK = dict(bottom=1.378 if MALE else 1.318, slope=0.9, half=0.05 if MALE else 0.045)   # the V was painted on VRoid's vest texture: cut in the mesh along
# the shirt placket island under it (measured: tip at 1.316, 3.9 cm each side at 1.359), 3 mm inside its edge


def vneck(ob):
    """Vest faces inside the V go (the placket under them shows), cut along planes for a clean edge; shape keys and
    weights ride along in bmesh."""
    v = VNECK
    ay = pp.AXIS[1]
    inside = lambda c: (c.y < ay and c.z > v["bottom"]  # noqa: E731
                        and abs(c.x) < min(v["half"], v["slope"] * (c.z - v["bottom"])))
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    zcap = v["bottom"] + v["half"] / v["slope"]
    for co, no in (((0, 0, v["bottom"]), (1, 0, -v["slope"])), ((0, 0, v["bottom"]), (1, 0, v["slope"])),
                   ((v["half"], 0, 0), (1, 0, 0)), ((-v["half"], 0, 0), (1, 0, 0))):
        fs = [f for f in bm.faces if f.material_index == 0 and f.calc_center_median().y < ay
              and f.calc_center_median().z > (v["bottom"] if no[2] else zcap) - 0.01]
        geo = list({x for f in fs for x in f.verts}) + list({e for f in fs for e in f.edges}) + fs
        bmesh.ops.bisect_plane(bm, geom=geo, plane_co=co, plane_no=no, dist=1e-5)
    drop = [f for f in bm.faces if f.material_index == 0 and inside(f.calc_center_median())]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print("escote en V: %d caras fuera" % len(drop))


def rib_mat(name, colour):
    """Knit rib: the vest's base and smoothness maps with a generated normal map of ribs along U."""
    s = dict(at.DECOR_BORDE, col=colour, emit=0.0, src="caban", rep=RIB["rep"], nor=RIB["depth"], mix=0.3)
    out = pp.unity_maps(name, s)
    n, k = 256, round(1.0 / (RIB["rep"] * RIB["period"]))   # ribs per tile
    x = np.arange(n) / n
    dh = np.cos(2 * np.pi * k * x) * 2 * np.pi * k / n * 0.6     # slope of a sine rib, per pixel
    nx = -dh / np.sqrt(1 + dh * dh)
    nz = 1 / np.sqrt(1 + dh * dh)
    img = np.zeros((n, n, 4), np.float32)
    img[..., 0] = (nx[None, :] * 0.5 + 0.5)
    img[..., 1] = 0.5
    img[..., 2] = (nz[None, :] * 0.5 + 0.5)
    img[..., 3] = 1.0
    im = bpy.data.images.new(name + "_nor", n, n, alpha=True, float_buffer=False)
    im.colorspace_settings.name = "Non-Color"
    im.pixels.foreach_set(img.ravel())
    im.filepath_raw, im.file_format = out["nor"], "PNG"
    im.save()
    bpy.data.images.remove(im)
    return pp.pbr_mat(name, dict(s, maps=out), sheen=at.SHEEN)


def rib(ob):
    """Rib bands on the vest at its hem, V neck and armholes: own material, UVs with U across the ribs (hem: arc
    round the torso; neck: height; armholes: angle round the armhole), so the ribs stand as on a knit vest."""
    me = ob.data
    P = np.array([v.co for v in (me.shape_keys.key_blocks[0].data if me.shape_keys else me.vertices)])
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.verts.ensure_lookup_table()
    bm.faces.ensure_lookup_table()
    vest = [f.material_index == 0 for f in bm.faces]
    edge = [v for v in bm.verts if any(vest[f.index] for f in v.link_faces)
            and (v.is_boundary or any(not vest[f.index] for f in v.link_faces))]
    elen = np.median([e.calc_length() for f in bm.faces if vest[f.index] for e in f.edges])
    kind = lambda c: "armhole" if abs(c.x) > 0.10 else "neck"  # noqa: E731
    band = {}
    for part in RIB:
        if part not in ("neck", "armhole"):
            continue
        front = {v for v in edge if kind(v.co) == part}
        seen = set()
        for _ in range(max(1, round(RIB[part] / elen))):
            ring = {f for v in front for f in v.link_faces if vest[f.index]} - seen
            seen |= ring
            front = {v for f in ring for v in f.verts}
        for f in seen:
            band.setdefault(f.index, part)
    # the hem is a roll turned inside (no open edge): its band by height, the roll included
    zmin = min(v.co.z for f in bm.faces if vest[f.index] for v in f.verts)
    for f in bm.faces:
        if vest[f.index] and max(v.co.z for v in f.verts) < zmin + RIB["hem"]:
            band[f.index] = "hem"
    mat = rib_mat("uniforme_chaleco_rib", RIB_COLOUR)
    me.materials.append(mat)
    k = len(me.materials) - 1
    bm.free()
    ax = np.array(pp.AXIS)
    uv = me.uv_layers.active.data
    for p in me.polygons:
        part = band.get(p.index)
        if part is None:
            continue
        p.material_index = k
        for li in p.loop_indices:
            q = P[me.loops[li].vertex_index]
            if part == "hem":
                u, v = np.arctan2(q[0] - ax[0], -(q[1] - ax[1])) * 0.15, q[2]
            elif part == "neck":
                u, v = q[2], q[0]
            else:
                u, v = np.arctan2(q[2] - 1.28 * tb.ZK, q[1] - ax[1]) * 0.06, abs(q[0])
            uv[li].uv = (u, v)
    print("rib: %d caras (ruedo %d, cuello %d, sisas %d), arista %.1f mm" % (len(band), *(list(band.values()).count(x) for x in ("hem", "neck", "armhole")), elen * 1000))


def bow(rig, ob):
    """VRoid's bow (Accessory) aligned to humano_f, 2 mm in front of the collar, rigid (the weights of the nearest
    garment vertex), moved on every key with the mean of the collar under it (book §19 child pieces, §20.4)."""
    tb.SRC_MAT = "Accessory"
    g = _import(rig)[0]
    tb.SRC_MAT = "Tops"
    V = np.array([v.co for v in g.data.vertices])
    V = V.mean(0) + (V - V.mean(0)) * BOW["scale"]
    F = [tuple(p.vertices) for p in g.data.polygons]
    bpy.data.objects.remove(g)
    kb = ob.data.shape_keys.key_blocks
    Q0 = np.array([v.co for v in kb[0].data])
    t = ad._tree(Q0)
    c = V.mean(0)
    near = [i for _, i, _ in t.find_n(c, BOW["near"])]
    # the tie rests on the shirt and goes under the vest (on everything, its tip over the closed V pushed it 4.5 cm out)
    # (VRoid's knot sits under the collar points: against the collar too it went 4.5 cm out) - the placket only
    on = [tuple(p.vertices) for p in ob.data.polygons
          if not MALE or (p.material_index == 1 and p.center.z < TIE_ON_Z)]
    bvh = BVHTree.FromPolygons([tuple(q) for q in Q0], on)
    need = 0.0
    for q in V:      # each bow point in front of the garment's front surface at its (x, z)
        hit = bvh.ray_cast(Vector((q[0], q[1] - 0.3, q[2])), Vector((0.0, 1.0, 0.0)), 0.6)[0]
        if hit is not None:
            need = max(need, q[1] - (hit.y - BOW["gap"]))
    V = V - np.array([0.0, need, 0.0])
    print("mono: %d vertices, adelantado %.1f mm" % (len(V), need * 1000))
    mat = pp.pbr_mat("uniforme_mono", dict(at.DECOR_BORDE, col=BOW["colour"], emit=0.0, **ad.TRIM_FABRIC), sheen=ad.TRIM_SHEEN)
    ad._child(ob, ob.name + "_mono", lambda Q: (V + (Q[near] - Q0[near]).mean(0), F),
              lambda W: ad._weights_near(ob, c[None])[:1].repeat(len(W), 0), np.zeros(len(V)), mat)


UNDER = dict(reach=0.015, depth=0.002, edge=0.004)   # shirt within 1.5 cm of the vest goes 2 mm under it (the sleeve
                                                      # caps poked white chips out at the armholes), not by its edges


def shirt_under(ob):
    """On the basis and every key: shirt vertices over the inside of the vest (not by its edges) go `depth` under it."""
    me = ob.data
    mi = np.array([p.material_index for p in me.polygons])
    F = [tuple(p.vertices) for p in me.polygons]
    vestf = [F[i] for i in np.where(mi != 1)[0]]
    vv = {i for f in vestf for i in f}
    sv = np.array(sorted({i for i in np.where(mi == 1)[0] for i in F[i]} - vv))
    sv_faces = {i for f in (F[k] for k in np.where(mi == 1)[0]) for i in f}
    edge = np.array(sorted(vv & sv_faces))
    kb = me.shape_keys.key_blocks
    moved = 0
    for k in kb:
        Q = np.array([v.co for v in k.data])
        bvh = BVHTree.FromPolygons([tuple(q) for q in Q], vestf)
        et = ad._tree(Q[edge]) if len(edge) else None
        for i in sv:
            loc, n, _, d = bvh.find_nearest(Vector(Q[i]), UNDER["reach"])
            if loc is None or (et is not None and et.find(loc)[2] < UNDER["edge"]):
                continue
            off = (Vector(Q[i]) - loc).dot(n)
            if off > -UNDER["depth"]:
                Q[i] = np.array(loc - n * UNDER["depth"])
                moved += k is kb[0]
        k.data.foreach_set("co", Q.ravel())
    me.update()
    print("camisa bajo el chaleco: %d vertices (base), %d claves" % (moved, len(kb)))


OVER = dict(gap=0.004, z=(1.06, 1.11), nt=120, dz=0.005, dilate=3, blur=3 if MALE else 0)   # the vest over the uniform skirt: below z[0] it stands
# gap out of the skirt (fading out up to z[1]); the skirt's band and pleats came out over the vest and its hem roll
# showed through them (photos: the vest covers the waistband). Needs uniforme_falda_f.blend (build the skirt first).
SKIRT_BLEND = os.path.join(ap.OUT, BOTTOM + ".blend")


def bottom_top():
    """Waistband top of the uniform's bottom (its basis); the over and tuck heights hang from it (skirt: 1.085)."""
    with bpy.data.libraries.load(SKIRT_BLEND) as (src, dst):
        dst.meshes = [BOTTOM]
    me = dst.meshes[0]
    z = max(v.co.z for v in me.vertices)
    bpy.data.meshes.remove(me)
    OVER["z"] = (z - 0.025, z + 0.025)
    TUCK_ST.update(cut=z - 0.04, fade=(z - 0.015, z + 0.025))
    print("pretina de %s a %.3f: sobre %.3f-%.3f, dentro corte %.3f" % (BOTTOM, z, *OVER["z"], TUCK_ST["cut"]))


def drop_roll(ob):
    """The vest hem's roll turned inside goes (faces of the vest's lowest 4 cm looking at the torso axis): pushed over
    the trousers it reached the outer layer and showed as a jagged grey rim."""
    ax = np.array(pp.AXIS)
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    zmin = min(v.co.z for f in bm.faces if f.material_index == 0 for v in f.verts)
    drop = []
    for f in bm.faces:
        c = f.calc_center_median()
        if f.material_index == 0 and c.z < zmin + 0.04:
            if f.normal.x * (c.x - ax[0]) + f.normal.y * (c.y - ax[1]) < 0:
                drop.append(f)
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print("rollo del ruedo: %d caras fuera" % len(drop))


def cut_hem(ob, z):
    """Faces wholly under z go (the tucked part inside the skirt past the band); keys and weights ride along."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    drop = [f for f in bm.faces if max(v.co.z for v in f.verts) < z]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print("camisa dentro: %d caras bajo %.3f fuera" % (len(drop), z))


def skirt_sections(key_name, skb, s0, nt, dz, ztop, inner, z0=None):
    """Skirt section radius on a (z, angle) grid for one key: the crests (max) or the inside (min), each angle
    interpolated in z between its filled cells (the skirt rows are ~2 cm apart). Returns (zs, ts, R)."""
    S = skb.get(key_name, skb[s0])
    ax = np.array(pp.AXIS)
    ts = np.linspace(-np.pi, np.pi, nt, endpoint=False)
    zs = np.arange(S[:, 2].min() if z0 is None else z0, ztop + dz, dz)
    S = S[S[:, 2] >= zs[0]]
    R = np.full((len(zs), len(ts)), np.inf if inner else 0.0)
    ti = ((np.arctan2(S[:, 0] - ax[0], -(S[:, 1] - ax[1])) + np.pi) / (2 * np.pi) * nt).astype(int) % nt
    zi = np.clip(((S[:, 2] - zs[0]) / dz).astype(int), 0, len(zs) - 1)
    (np.minimum if inner else np.maximum).at(R, (zi, ti), np.linalg.norm(S[:, :2] - ax, axis=1))
    for j in range(len(ts)):
        ok = np.isfinite(R[:, j]) & (R[:, j] > 0)
        if ok.sum() >= 2:
            R[:, j] = np.interp(zs, zs[ok], R[ok, j])
    # columns with no vertex at all (the trousers' ~1 cm mesh left many 3-degree columns empty: lumps on the vest)
    for i in range(len(zs)):
        ok = np.isfinite(R[i]) & (R[i] > 0)
        if 2 <= ok.sum() < len(ts):
            R[i] = np.interp(ts, ts[ok], R[i, ok], period=2 * np.pi)
    return zs, ts, R


def tuck(ob, body):
    """Vest (and rib) vertices under the band go TUCK_ST['gap'] inside the skirt's inner radius (fading out up to
    fade[1]), per shape key: the skirt lies over the tucked top; never closer than TUCK_ST['skin'] to the skin of that
    key (the band sits 4 mm over the hull: 2 mm under it put the top 9 mm into the body with Waist_Wide)."""
    bkb = body.data.shape_keys.key_blocks
    body.data.calc_loop_triangles()
    BT = np.array([t.vertices[:] for t in body.data.loop_triangles])
    with bpy.data.libraries.load(SKIRT_BLEND) as (src, dst):
        dst.meshes = [BOTTOM]
    sme = dst.meshes[0]
    skb = {k.name: np.array([v.co for v in k.data]) for k in sme.shape_keys.key_blocks}
    s0 = sme.shape_keys.key_blocks[0].name
    me = ob.data
    ax = np.array(pp.AXIS)
    vest = np.zeros(len(me.vertices), bool)
    for p in me.polygons:
        if p.material_index != 1:
            vest[list(p.vertices)] = True
    nt, dz = OVER["nt"], OVER["dz"]
    moved = 0
    for k in me.shape_keys.key_blocks:
        zs, ts, R = skirt_sections(k.name, skb, s0, nt, dz, TUCK_ST["fade"][1], True)
        R = np.minimum(R, np.minimum(np.roll(R, 1, 1), np.roll(R, -1, 1)))
        Q = np.array([v.co for v in k.data])
        m = vest & (Q[:, 2] < TUCK_ST["fade"][1])
        xy = Q[m, :2] - ax
        r = np.linalg.norm(xy, axis=1)
        t = np.arctan2(xy[:, 0], -xy[:, 1])
        lim = R[np.clip(((Q[m, 2] - zs[0]) / dz).astype(int), 0, len(zs) - 1),
                (((t + np.pi) / (2 * np.pi) * nt).astype(int)) % nt] - TUCK_ST["gap"]
        f = 1 - tb.smoothstep(TUCK_ST["fade"][0], TUCK_ST["fade"][1], Q[m, 2])
        rn = np.minimum(r, r + (lim - r) * f)
        Q[m, :2] = ax + xy / np.maximum(r, 1e-6)[:, None] * rn[:, None]
        # never closer than `skin` to this key's skin (sections of a ~1.5 cm body mesh left most 3-degree cells
        # empty: a floor from them did nothing): out along the skin normal
        PB = np.array([v.co for v in (bkb[k.name] if k.name in bkb else bkb[0]).data])
        ix = np.where(m)[0]
        tri, bary, d = tb.bary_bind(Q[ix], PB, BT)
        N = (tb.vnormals(PB, BT)[tri] * bary[:, :, None]).sum(1)
        N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
        low = d < TUCK_ST["skin"]
        Q[ix[low]] += N[low] * (TUCK_ST["skin"] - d[low])[:, None]
        k.data.foreach_set("co", Q.ravel())
        moved = max(moved, int((rn < r - 1e-5).sum()))
    me.update()
    bpy.data.meshes.remove(sme)
    print("camisa dentro de la falda: hasta %d vertices adentro por clave" % moved)


def over_near(ob):
    """Trousers (fitted, no pleats): only the vest vertices that reach the trousers go out along their surface normal
    to OVER['gap'] (fading out up to the band), per key; the section envelope of over_skirt made the vest flare
    over the hips in bumps."""
    with bpy.data.libraries.load(SKIRT_BLEND) as (src, dst):
        dst.meshes = [BOTTOM]
    sme = dst.meshes[0]
    F = [tuple(p.vertices) for p in sme.polygons]
    skb = {k.name: [v.co.copy() for v in k.data] for k in sme.shape_keys.key_blocks}
    s0 = sme.shape_keys.key_blocks[0].name
    me = ob.data
    vest = np.zeros(len(me.vertices), bool)
    for p in me.polygons:
        if p.material_index != 1:
            vest[list(p.vertices)] = True
    moved = 0
    for k in me.shape_keys.key_blocks:
        bvh = BVHTree.FromPolygons(skb.get(k.name, skb[s0]), F)
        Q = np.array([v.co for v in k.data])
        n = 0
        for i in np.where(vest & (Q[:, 2] < OVER["z"][1]))[0]:
            loc, nrm, _, _ = bvh.find_nearest(Vector(Q[i]), 0.05)
            if loc is None:
                continue
            off = (Vector(Q[i]) - loc).dot(nrm)
            f = 1 - tb.smoothstep(OVER["z"][0], OVER["z"][1], Q[i, 2])
            if off < OVER["gap"] and f > 0:
                Q[i] = np.array(Q[i]) + np.array(nrm) * (OVER["gap"] - off) * f
                n += 1
        k.data.foreach_set("co", Q.ravel())
        moved = max(moved, n)
    me.update()
    bpy.data.meshes.remove(sme)
    print("chaleco sobre el pantalon: hasta %d vertices afuera por clave" % moved)


def over_skirt(ob):
    """Vest (and its rib) vertices out of the skirt's section radius at their angle and height, measured on the basis
    only; the same push goes on every key, then over_near clears what each key's skirt adds. Per-key sections were noise
    (the hem moved 9-14 cm with Hips_Wide, Thighs_Thin, Hips_Narrow while the skirt moves 1-3 cm: the vest opened like a
    ruffle in Unity, author 2026-11-25)."""
    me = ob.data
    before = {k.name: np.array([v.co for v in k.data]) for k in me.shape_keys.key_blocks}
    _over_skirt_sections(ob, basis_only=True)
    kb = me.shape_keys.key_blocks
    push = np.array([v.co for v in kb[0].data]) - before[kb[0].name]
    for k in kb[1:]:
        k.data.foreach_set("co", (before[k.name] + push).ravel())
    me.update()
    over_near(ob)


def _over_skirt_sections(ob, basis_only=False):
    """Vest (and its rib) vertices out of the skirt's section radius at their angle and height, per shape key (the
    skirt's key of the same name, or its basis)."""
    if not os.path.exists(SKIRT_BLEND):
        print("AVISO: sin %s, el chaleco no se mide sobre la falda" % SKIRT_BLEND)
        return
    with bpy.data.libraries.load(SKIRT_BLEND) as (src, dst):
        dst.meshes = [BOTTOM]
    sme = dst.meshes[0]
    skb = {k.name: np.array([v.co for v in k.data]) for k in sme.shape_keys.key_blocks}
    s0 = sme.shape_keys.key_blocks[0].name
    me = ob.data
    ax = np.array(pp.AXIS)
    vest = np.zeros(len(me.vertices), bool)
    for p in me.polygons:
        if p.material_index != 1:       # vest and rib, not the shirt
            vest[list(p.vertices)] = True
    moved = 0
    for k in me.shape_keys.key_blocks[:1] if basis_only else me.shape_keys.key_blocks:
        # the bottom's crests per (height, angle), interpolated between its rows and across empty columns; then
        # widened over a pleat (OVER['dilate'] bins) so the vest clears the pleat crests, and one mean across angles
        zs, ts, R = skirt_sections(k.name, skb, s0, OVER["nt"], OVER["dz"], OVER["z"][1], False)
        D = R.copy()
        for k_ in range(1, OVER["dilate"] + 1):
            D = np.maximum(D, np.maximum(np.roll(R, k_, 1), np.roll(R, -k_, 1)))
        R = (np.roll(D, 1, 1) + D + np.roll(D, -1, 1)) / 3
        for _ in range(OVER["blur"]):       # smooth in height too (the vest stood in bumps over the trousers)
            R = (np.vstack([R[:1], R[:-1]]) + R + np.vstack([R[1:], R[-1:]])) / 3
        Q = np.array([v.co for v in k.data])
        m = vest & (Q[:, 2] < OVER["z"][1]) & (Q[:, 2] > zs[0])
        xy = Q[m, :2] - ax
        r = np.linalg.norm(xy, axis=1)
        t = np.arctan2(xy[:, 0], -xy[:, 1])
        need = R[np.clip(((Q[m, 2] - zs[0]) / OVER["dz"]).astype(int), 0, len(zs) - 1),
                 (((t + np.pi) / (2 * np.pi) * OVER["nt"]).astype(int)) % OVER["nt"]] + OVER["gap"]
        f = 1 - tb.smoothstep(OVER["z"][0], OVER["z"][1], Q[m, 2])
        rn = np.maximum(r, r + (need - r) * f)
        Q[m, :2] = ax + xy / np.maximum(r, 1e-6)[:, None] * rn[:, None]
        k.data.foreach_set("co", Q.ravel())
        moved = max(moved, int((rn > r + 1e-5).sum()))
    me.update()
    bpy.data.meshes.remove(sme)
    print("chaleco sobre la falda: hasta %d vertices afuera por clave" % moved)


def finish(body, rig, ob):
    me = ob.data
    me.materials.append(pp.pbr_mat("uniforme_camisa", dict(at.DECOR_BORDE, col=SHIRT, emit=0.0, src="rough_linen",
                                                          rep=5.0, nor=1.0, mix=0.5), sheen=at.SHEEN))
    a = me.attributes.get(PIECE)
    assert a is not None, "the piece tag did not survive the build"
    v = [0] * len(me.polygons)
    a.data.foreach_get("value", v)
    me.polygons.foreach_set("material_index", v)
    print("caras: chaleco %d, camisa %d" % (v.count(0), v.count(1)))
    vneck(ob)
    if MALE:
        drop_roll(ob)
    bottom_top()
    if TUCK:
        cut_hem(ob, TUCK_ST["cut"])
    rib(ob)
    if "sinsobre" not in sys.argv:      # diagnosis switch
        tuck(ob, body) if TUCK else (over_near(ob) if MALE else over_skirt(ob))
    shirt_under(ob)
    bow(rig, ob)


tb.POST = finish


def quick_look(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(tb.TILES, exist_ok=True)
    pg.reset_pose(rig)
    fp.arms_down(rig, 1.0)
    row = [ap.tile(rig, rz, v, os.path.join(tb.TILES, "q_%d.png" % i), *tb.FRAME)
           for i, (v, rz) in enumerate((("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)))]
    close = [ap.tile(rig, rz, v, os.path.join(tb.TILES, "c_%d.png" % i), z, 0.30)
             for i, (v, rz, z) in enumerate((("V de cerca", 0, 1.27), ("sisa", -60, 1.24), ("ruedo", -30, 1.0),
                                             ("espalda", 150, 1.2)))]
    pg.stitch([row, close], os.path.join(tb.TILES, "rapida.png"))
    pg.reset_pose(rig)


SHAPES = ("Hips_Wide", "Thighs_Thick", "Waist_Wide", "Belly_Big", "Weight_Heavy", "Glutes_Big", "Shoulders_Wide",
          "Madura_Cadera", "Madura_Muslos")    # other bodies (author: hips, thighs, mature), each at 100 %


def measure_shapes(body, rig, ob):
    lib = np.array([d.color[0] for d in ob.data.color_attributes[at.FREE_ATTR].data])
    arm = {g.index for g in ob.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    armw = np.array([sum(x.weight for x in v.groups if x.group in arm) for v in ob.data.vertices])
    fixed = (lib < 0.005) & (armw < 0.5)
    names = [n for n in SHAPES if n in body.data.shape_keys.key_blocks and n in ob.data.shape_keys.key_blocks]
    for lab, fn in tb.POSES[:3]:
        pg.reset_pose(rig)
        fn(rig, tb.kpose())
        for n in names:
            for bar in (0, 100) if 100 in tb.BAR else (0,):
                tb.set_bar(body, ob, bar, ST["nipple"])
                for o in (body, ob):
                    o.data.shape_keys.key_blocks[n].value = 1.0
                bpy.context.view_layer.update()
                k, mm = tb.inside(body, ob, fixed)
                print("MEDIDA %-12s %-14s busto %3d: %4d vertices dentro del cuerpo (max %.1f mm)" % (lab, n, bar, k, mm))
                for o in (body, ob):
                    o.data.shape_keys.key_blocks[n].value = 0.0
    print("claves de forma sin medir (faltan en el cuerpo): %s" % [n for n in SHAPES if n not in names])
    pg.reset_pose(rig)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    sys.stdout.reconfigure(line_buffering=True)
    if "quick" in args:
        b, r = pg.open_sex(SX)
        o = tb.build(b, r, ST, keys=False)
        finish(b, r, o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, tb.NAME + "_rapida.blend"))
        quick_look(b, r, o)
    elif "sheetonly" in args:
        tb.main(args)
    else:
        b, r = pg.open_sex(SX)
        o = tb.build(b, r, ST)
        finish(b, r, o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, tb.NAME + ".blend"))
        tb.measure(b, r, o)
        measure_shapes(b, r, o)
