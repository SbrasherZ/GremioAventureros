"""School uniform top for humano_f, the starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md):
VRoid AvatarSample_D's sweater vest with the white shirt's sleeves, collar and placket (one piece: there is no shirt
under the vest in the source), fitted and draped with tela_base (no skirt path). Common.

    blender --background --factory-startup --python uniforme_f.py [-- hombre dentro quick | crudo | sheetonly]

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
import uniforme_camisa as uc  # noqa: E402

# "hombre": the boys' uniform of VRoid Sakurada Fumiriya on humano_m (same build: vest, shirt pieces, tie)
MALE = "hombre" in sys.argv
SX = "m" if MALE else "f"
tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "Sakurada Fumiriya.vrm" if MALE else "AvatarSample_D.vrm")
tb.SRC_MAT = "Tops"
tb.NAME = "uniforme_arriba_" + SX
tb.SHEET = os.path.join(pg.GAL, tb.NAME + ".png")
tb.TILES = os.path.join(ap.OUT, "_tiles_uniforme_" + SX)
tb.PUSH_Z = (0.95, 0.99, 1.30, 1.36)     # the vest hangs to the hip: the cut (hull + cenido) reaches the band grown over the bottom,
# which brings it back to the hip down to its hem (grow_hem)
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
        if part == "hem":       # the face where the angle wraps round
            top = max(uv[li].uv.x for li in p.loop_indices)
            for li in p.loop_indices:
                if uv[li].uv.x < top - 0.15 * np.pi:
                    uv[li].uv.x += 0.15 * 2 * np.pi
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
    if MALE:    # the tie's band round the neck: under the collar now
        lab = tb.islands(len(V), np.array([e.vertices[:] for e in g.data.edges]))
        band = {k for k in set(lab) if V[lab == k][:, 1].max() > 0}
        F = [f for f in F if lab[f[0]] not in band]
        used = sorted({i for f in F for i in f})
        at_ = {i: j for j, i in enumerate(used)}
        V, F = V[used], [tuple(at_[i] for i in f) for f in F]
    bpy.data.objects.remove(g)
    kb = ob.data.shape_keys.key_blocks
    Q0 = np.array([v.co for v in kb[0].data])
    t = ad._tree(Q0)
    c = V.mean(0)
    near = [i for _, i, _ in t.find_n(c, BOW["near"])]
    # the tie rests on the shirt and goes under the vest (on everything, its tip over the closed V pushed it 4.5 cm out)
    on = [tuple(p.vertices) for p in ob.data.polygons if not MALE or p.material_index == 1]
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


OVER = dict(z=(1.06, 1.11))   # the bottom's waistband top +- 2.5 cm. Needs the bottom's .blend (build the skirt or the trousers first)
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


HEM = dict(over=0.030, end=0.004, rows=16, gap=0.0045, skin=0.006, dilate=3, blur=24, lip=0.003, turn=0.006)
# m over the bottom's waistband where the vest is cut, and over VRoid's lowest point where the new hem ends; rows of the band
# grown down from the cut; m it stands out of the bottom under it and of the skin; its radius widened over that many columns and evened out
# that many rounds; the edge's thickness and how far it turns up inside


def cut_vest(ob):
    """VRoid's hem is a roll turned inside, torn at the back (teeth, dark slits, a notch; author 2026-11-30): the vest is cut
    flat over it. Returns (z of the cut, z of the hem)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    vest = lambda f: f.material_index != 1  # noqa: E731
    z0 = min(v.co.z for f in bm.faces if vest(f) for v in f.verts)
    z = OVER["z"][1] - 0.025 + HEM["over"]
    fs = [f for f in bm.faces if vest(f)]
    geo = list({v for f in fs for v in f.verts}) + list({e for f in fs for e in f.edges}) + fs
    bmesh.ops.bisect_plane(bm, geom=geo, plane_co=(0, 0, z), plane_no=(0, 0, 1), dist=1e-5, clear_inner=True)
    # what is left of the roll inside: loose islands
    seen, isl = set(), []
    for f0 in bm.faces:
        if f0 in seen or not vest(f0):
            continue
        st, c = [f0], []
        seen.add(f0)
        while st:
            f = st.pop()
            c.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen and vest(g):
                        seen.add(g)
                        st.append(g)
        isl.append(c)
    big = max(isl, key=len)
    bmesh.ops.delete(bm, geom=[f for c in isl if c is not big for f in c], context="FACES")
    bmesh.ops.delete(bm, geom=[x for x in bm.verts if not x.link_faces], context="VERTS")
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    print("ruedo: chaleco cortado a %.3f (ruedo %.3f), %d islas fuera" % (z, z0 + HEM["end"], len(isl) - 1))
    return z, z0 + HEM["end"]


VEST = dict(rounds=14, skin=0.0045)


def even_vest(ob, skin):
    """The vest's surface evened out (its sides stood in ripples, its shoulders in creases), the open edges held, and
    VEST['skin'] off the skin of every key."""
    mean = uc.neighbour_mean(ob.data)
    VT = np.unique(uc._tris(ob, lambda p: p.material_index != 1))
    held = {v for lp in uc.loops(ob) for v in lp}
    ix = np.array([i for i in VT if i not in held])
    Qs = uc.coords(ob)
    for n, Q in Qs.items():
        for _ in range(VEST["rounds"]):
            Q[ix] = 0.5 * Q[ix] + 0.5 * mean(Q)[ix]
        B = skin.at(n)
        tri, bary, d = tb.bary_bind(Q[ix], B, skin.T)
        N = uc._unit((tb.vnormals(B, skin.T)[tri] * bary[:, :, None]).sum(1))
        need = np.zeros((len(Q), 1))
        need[ix, 0] = np.maximum(0.0, VEST["skin"] - d) * (d > -0.02)
        for _ in range(3):
            need[ix] = np.maximum(need[ix], mean(need)[ix])
        Q[ix] += N * need[ix]
    uc.put(ob, Qs)


def slide(ob, lp, rounds=30, even=4):
    """The cut's points slid along it to even angles (its zigzag drew creases down the band), where the cut is on every key."""
    ax = np.array(pp.AXIS)
    Qs = uc.coords(ob)
    for Q in Qs.values():
        P = Q[lp]
        t = np.unwrap(np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1])))
        turn = 2 * np.pi * np.sign(t[-1] - t[0])
        w = t.copy()
        for _ in range(rounds):
            w = 0.5 * w + 0.25 * (np.concatenate([[w[-1] - turn], w[:-1]]) + np.concatenate([w[1:], [w[0] + turn]]))
        o = np.argsort(t)
        r = np.interp(w, t[o], np.linalg.norm(P[:, :2] - ax, axis=1)[o], period=2 * np.pi)
        z = np.interp(w, t[o], P[o, 2], period=2 * np.pi)
        for _ in range(even):
            r = 0.5 * r + 0.25 * (np.roll(r, 1) + np.roll(r, -1))
            z = 0.5 * z + 0.25 * (np.roll(z, 1) + np.roll(z, -1))
        Q[lp] = np.column_stack([ax[0] + np.sin(w) * r, ax[1] - np.cos(w) * r, z])
    uc.put(ob, Qs)
    uc.smooth_loops(ob, [list(lp)], 0)


def grow_hem(ob, skin, zc, zh, inside=False):
    """The vest's band from the cut down to its hem, grown over the bottom it is worn on: every column stands HEM['gap'] out
    of the bottom's own key, evened out round the body, and ends in an edge with thickness. The skin's weights. inside: worn
    tucked, TUCK_ST['gap'] inside the bottom and off the skin."""
    h = HEM
    with bpy.data.libraries.load(SKIRT_BLEND) as (src, dst):
        dst.meshes = [BOTTOM]
    sme = dst.meshes[0]
    SF = [tuple(p.vertices) for p in sme.polygons]
    SK = {k.name: np.array([v.co for v in k.data]) for k in sme.shape_keys.key_blocks}
    s0 = sme.shape_keys.key_blocks[0].name
    me = ob.data
    ax = np.array(pp.AXIS)
    Q0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    lp = np.array(min(uc.loops(ob), key=lambda x: Q0[x][:, 2].mean()))
    slide(ob, lp)
    Q0 = np.array([v.co for v in me.shape_keys.key_blocks[0].data])
    assert abs(Q0[lp][:, 2] - zc).max() < 0.01, (Q0[lp][:, 2].min(), Q0[lp][:, 2].max(), zc)
    ang = lambda P: np.arctan2(P[:, 0] - ax[0], -(P[:, 1] - ax[1]))  # noqa: E731
    if np.unwrap(ang(Q0[lp]))[-1] < np.unwrap(ang(Q0[lp]))[0]:
        lp = lp[::-1]
    n = len(lp)
    t = np.unwrap(ang(Q0[lp]))
    even_t = np.linspace(0, 2 * np.pi, n, endpoint=False)
    even_t += (t - even_t).mean()       # the rows go to even columns: the cut's own zigzag drew creases down the band
    ray = np.column_stack([np.sin(even_t), -np.cos(even_t)])
    r0 = np.linalg.norm(Q0[lp][:, :2] - ax, axis=1)
    trunk = skin.T[(np.abs(skin.P[skin.T][:, :, 0]) < 0.28).all(1) & (skin.P[skin.T][:, :, 2] > zh - 0.25).all(1)
                   & (skin.P[skin.T][:, :, 2] < zc + 0.2).all(1)].tolist()
    us = np.linspace(0, 1, h["rows"] + 1)[1:]
    cache = {}

    def radii(bvh, z, inner=False):
        """Outermost (or innermost) hit of a horizontal ray per column at its own height."""
        out = np.zeros(n)
        for j in range(n):
            way = Vector((ray[j][0], ray[j][1], 0))
            axis = Vector((ax[0], ax[1], z[j]))
            hit = (bvh.ray_cast(axis, way, 0.6) if inner else bvh.ray_cast(axis + way * 0.6, -way, 0.59))[0]
            if hit is not None:
                out[j] = np.hypot(hit.x - ax[0], hit.y - ax[1])
        return out

    def geo(Q, key):
        if key in cache:
            return cache[key]
        E = Q[lp]
        r = np.linalg.norm(E[:, :2] - ax, axis=1)
        dz = E[:, 2] - Q0[lp][:, 2]
        S, B = SK.get(key, SK[s0]), skin.at(key)
        tgt = []
        over, flesh = BVHTree.FromPolygons(S.tolist(), SF), BVHTree.FromPolygons(B.tolist(), trunk)
        for u in us:
            z = zc + (zh - zc) * u + dz * (1 - u)
            if inside:
                B_, S_ = radii(flesh, z) + TUCK_ST["skin"], radii(over, z, True) - TUCK_ST["gap"]
                R = np.maximum(B_, np.where(S_ > 0, np.minimum(S_, B_ + h["skin"]), B_ + h["skin"]))
                tgt.append(R)
                continue
            R = np.maximum(radii(over, z) + h["gap"], radii(flesh, z) + h["skin"])
            D = R.copy()
            for k in range(1, h["dilate"] + 1):
                D = np.maximum(D, np.maximum(np.roll(R, k), np.roll(R, -k)))
            even = lambda X, m: X if m == 0 else even(0.5 * X + 0.25 * (np.roll(X, 1) + np.roll(X, -1)), m - 1)  # noqa: E731
            D = even(D, h["blur"])
            for _ in range(4):      # what still comes out of it, itself evened out
                D = D + even(np.maximum(0.0, R - D), h["blur"] // 2)
            tgt.append(D)
        tgt = np.array(tgt)
        for _ in range(8):      # even down the band too, never in
            m = tgt.copy()
            m[1:-1] = 0.5 * tgt[1:-1] + 0.25 * (tgt[:-2] + tgt[2:])
            tgt = np.maximum(tgt, m)
        rows = [E]
        for i, u in enumerate(us):
            at_t = t + (even_t - t) * tb.smoothstep(0.0, 0.25, u)
            dirs = np.column_stack([np.sin(at_t), -np.cos(at_t)])
            rr = tgt[i] + (r - tgt[0]) * (1 - tb.smoothstep(0.0, 0.35 if inside else 0.95, u))
            z = zc + (zh - zc) * u + dz * (1 - u)
            rows.append(np.column_stack([ax + dirs * rr[:, None], z]))
        L = rows[-1]
        inward = np.column_stack([-ray, np.zeros(n)])
        rows.append(L + inward * h["lip"] * 0.5 - [0, 0, h["lip"] * 0.5])
        rows.append(L + inward * h["lip"])
        rows.append(L + inward * h["lip"] + [0, 0, h["turn"]])
        V = np.vstack(rows)
        cache[key] = V, uc._grid(len(rows), n, True)
        return cache[key]

    V0 = geo(Q0, me.shape_keys.key_blocks[0].name)[0]
    tri, bary, _ = tb.bary_bind(V0, skin.P, np.array(trunk))
    W = uc._weights(ob, skin, (skin.W[tri] * bary[:, :, None]).sum(1))
    OW = uc._own_weights(ob)
    f = np.clip(np.repeat(np.concatenate([[0], us, [1, 1, 1]]), n) / 0.4, 0, 1)[:, None]
    W = uc._trim_weights((1 - f) * np.tile(OW[lp], (len(V0) // n, 1)) + f * W)
    nr = len(V0) // n
    ad._child(ob, "ruedo", geo, lambda V: W, np.zeros(len(W)), me.materials[0], keyed=True)
    # the columns meet the cut vertex for vertex: welded
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    bm.verts.ensure_lookup_table()
    start = len(bm.verts) - len(V0)
    bmesh.ops.weld_verts(bm, targetmap={bm.verts[start + c]: bm.verts[int(lp[c])] for c in range(n)})
    bmesh.ops.recalc_face_normals(bm, faces=[f for f in bm.faces if f.material_index != 1])
    bm.to_mesh(ob.data)
    bm.free()
    ob.data.update()
    bpy.data.meshes.remove(sme)
    print("ruedo: %d columnas, %d filas, radio %.0f-%.0f mm" % (n, nr, 1000 * r0.min(), 1000 * r0.max()))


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
    uc.drop_shirt(ob)
    skin = uc.Skin(body, rig)
    if not MALE:
        uc.cut_armholes(ob)
    uc.smooth_loops(ob, [lp for lp in uc.loops(ob) if len(lp) > 20])
    even_vest(ob, skin)
    uc.panel(ob, VNECK)
    vneck(ob)
    bottom_top()
    zc, zh = cut_vest(ob)
    grow_hem(ob, skin, zc, TUCK_ST["cut"] if TUCK else zh, inside=TUCK)
    rib(ob)
    shirt = me.materials[1]
    uc.sleeves(ob, rig, skin, shirt)
    uc.arm_lining(ob, skin, shirt)
    uc.lining(ob, skin, me.materials[0])
    uc.face_out(ob, skin)
    uc.collar(ob, rig, skin, shirt)     # last: a fold has an inside, face_out would turn it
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
        raw = os.path.join(ap.OUT, tb.NAME + "_crudo.blend")
        if "crudo" in args:     # the last build, only the finishing steps again
            bpy.ops.wm.open_mainfile(filepath=raw)
            b = bpy.data.objects["humano_" + SX]
            r, o = b.find_armature(), bpy.data.objects[tb.NAME]
        else:
            o = tb.build(b, r, ST)
            bpy.ops.wm.save_as_mainfile(filepath=raw)
        finish(b, r, o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, tb.NAME + ".blend"))
        if "nomide" in args:
            sys.exit()
        tb.measure(b, r, o)
        measure_shapes(b, r, o)
