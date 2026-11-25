"""The bust binding ("venda", sarashi): white cloth strips wound tight around the chest (author, 2026-11-24, ref: a
bandage over a flattened bust). The player turns it on in the inventory; the game then caps the "Busto" bar at
BustBar.ClosedPlateMax (35) so the closed peto fits, and shows this piece when nothing covers it.

    blender --background --factory-startup --python femenina_venda.py [-- nosheet export]

Each strip is pulled tight: its section is the convex hull of the torso's skin section (it bridges the cleavage),
held flat across its height. The bust keys are not copied: the strips are rebuilt on the body with Bust_Small,
Bust_15 and Bust_35 at 1 (same grid, so each build is a shape key); the other creator keys come by Surface Deform.
One layer of cloth (two-sided material in Unity), torso bones only (the bound bust does not bounce).
Out: salida/Armaduras/venda_f.blend/.fbx, docs/galeria/personajes/venda_f.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_peto as pa  # noqa: E402  (skin_from_body)
import armadura_peto_placas as pp  # noqa: E402  (AXIS, pbr_mat, world_uv, review_light)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import armadura_piernas as al  # noqa: E402  (ARM_BONES)
import armadura_tela as at  # noqa: E402  (DECOR_BORDE)
import femenina_peto as fp  # noqa: E402  (bind_keys, smooth_keys, arms_down)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

NAME = "venda_f"
RARITY = "Comun"
SHEET = os.path.join(pg.GAL, "venda_f.png")
BUST_KEYS = ("Bust_Small", "Bust_15", "Bust_35")   # the bar is capped at 35 while it is worn
STRIPS = 4
Z0 = 1.163          # bottom of the lowest strip, under the bust at bar 35 (its lowest skin: 1.158 front)
STRIP_H = 0.036     # strip height (m); 0.048 read too big (author, 2026-11-24)
OVERLAP = 0.006     # each strip covers the top of the one below
TILT = 0.010        # strips wind a little up and down around the body (m), each with its own phase
EASE = 0.0010       # over the skin (2 mm with the layers and lip read as standing off: "muy al aire")
LAYER = 0.0008      # each strip this much further out than the one below (no z-fighting where they overlap)
PHASE_STEP = 0.35    # each strip's wave a little behind the one below (rad)
LIP = 0.0012        # the bottom edge of each strip stands out this much more: a line where it overlaps
HOLD = 0.15         # share of the strip's widest section it keeps across its height (0.65 pressed the bust flat)
WRINKLE = 0.0008    # radial crumple along the strip (m)
NT, NV = 144, 6     # columns around, rows across a strip
ROW_DZ = 0.004      # skin sections every 4 mm
MAT = dict(at.DECOR_BORDE, col=(0.86, 0.86, 0.84), emit=0.0)   # white linen (brighter, or with emission, the strips washed out)
LIMB = ("UpperArm", "LowerArm", "Hand", "Thumb", "Index", "Middle", "Ring", "Little")
ARM_X = 0.16        # |x| past this in the T pose is arm, not torso


def hull_radius(pts, ts):
    """Radius from the axis to the convex hull of 2D points along each angle t (0 = front, -Y)."""
    p = sorted(map(tuple, pts))

    def half(seq):
        h = []
        for q in seq:
            while len(h) >= 2 and (h[-1][0] - h[-2][0]) * (q[1] - h[-2][1]) - (h[-1][1] - h[-2][1]) * (q[0] - h[-2][0]) <= 0:
                h.pop()
            h.append(q)
        return h
    lo, up = half(p), half(reversed(p))
    H = np.array(lo[:-1] + up[:-1])     # counter-clockwise
    e = np.roll(H, -1, axis=0) - H
    n = np.stack([e[:, 1], -e[:, 0]], 1)    # outward edge normals
    c = (n * H).sum(1)
    D = np.stack([np.sin(ts), -np.cos(ts)], 1)
    nd = D @ n.T                            # (angles, edges)
    with np.errstate(divide="ignore", invalid="ignore"):
        r = np.where(nd > 1e-12, c[None, :] / nd, np.inf)
    return r.min(1)                         # the ray leaves the convex hull through its nearest facing edge


def section_map(P, keep, zs, ts, E):
    """R[z, t]: hull radius of the torso skin's section by the plane at each z (edges E crossing it; the VRoid back
    is coarse: a band of vertices often held none of the back)."""
    ax = np.array(pp.AXIS)
    E = E[keep[E[:, 0]] & keep[E[:, 1]]]
    za, zb = P[E[:, 0], 2], P[E[:, 1], 2]
    R = np.empty((len(zs), len(ts)))
    for i, z in enumerate(zs):
        m = (za - z) * (zb - z) <= 0
        m &= za != zb
        u = (z - za[m]) / (zb[m] - za[m])
        Q = P[E[m, 0], :2] + (P[E[m, 1], :2] - P[E[m, 0], :2]) * u[:, None]
        R[i] = hull_radius(Q - ax, ts)
    return R


def strip_points(R, zs, ts, seed=7):
    """Every strip's grid (NT x NV) around the body, from the hull map R."""
    rng = np.random.default_rng(seed)
    ax = np.array(pp.AXIS)
    pts = []
    ph0 = rng.uniform(0, 2 * math.pi)
    for i in range(STRIPS):
        ph, ph2 = ph0 + PHASE_STEP * i, rng.uniform(0, 2 * math.pi)     # near parallel: no skin between strips
        base = Z0 + i * (STRIP_H - OVERLAP)
        for j, t in enumerate(ts):
            zc = base + STRIP_H / 2 + TILT * math.sin(t + ph)
            col = np.array([np.interp(z, zs, R[:, j]) for z in np.linspace(zc - STRIP_H / 2, zc + STRIP_H / 2, NV)])
            widest = col.max()
            for k, v in enumerate(np.linspace(-0.5, 0.5, NV)):
                r = max(col[k], HOLD * widest + (1 - HOLD) * col[k])
                r += EASE + i * LAYER + WRINKLE * math.sin(19 * t + ph2) * (1 - (2 * v) ** 2) + LIP * (k == 0)
                pts.append((ax[0] + r * math.sin(t), ax[1] - r * math.cos(t), zc + v * STRIP_H))
    return np.array(pts)


def build(body, rig):
    kb = body.data.shape_keys.key_blocks
    basis = np.array([v.co for v in kb[0].data])
    # torso skin: the shoulder blades weigh on Shoulder (al.ARM_BONES), so only the limb itself is left out
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in LIMB)}
    keep = np.array([sum(x.weight for x in v.groups if x.group in arm) < 0.5 for v in body.data.vertices])
    keep &= np.abs(basis[:, 0]) < ARM_X
    ts = np.linspace(math.pi, 3 * math.pi, NT, endpoint=False)    # the seam at the back
    zs = np.arange(Z0 - 0.02, Z0 + STRIPS * STRIP_H + 0.02, ROW_DZ)
    E = np.array([e.vertices[:] for e in body.data.edges])
    shapes = {None: strip_points(section_map(basis, keep, zs, ts, E), zs, ts)}
    for n in BUST_KEYS:
        P = np.array([v.co for v in kb[n].data])
        shapes[n] = strip_points(section_map(P, keep, zs, ts, E), zs, ts)
    bm = bmesh.new()
    vs = [bm.verts.new(p) for p in shapes[None]]
    per = NT * NV
    for i in range(STRIPS):
        for j in range(NT):
            j2 = (j + 1) % NT
            for k in range(NV - 1):
                a, b = i * per + j * NV + k, i * per + j2 * NV + k
                bm.faces.new((vs[a], vs[b], vs[b + 1], vs[a + 1]))
    me = bpy.data.meshes.new(NAME)
    bm.to_mesh(me)
    bm.free()
    ob = bpy.data.objects.new(NAME, me)
    bpy.context.scene.collection.objects.link(ob)
    me.materials.append(pp.pbr_mat("decor_borde_venda", MAT, sheen=at.SHEEN))
    pp.world_uv(ob)
    pa.skin_from_body(ob, body, rig)
    lone = [v.index for v in me.vertices if sum(g.weight for g in v.groups) < 1e-4]
    if lone:
        ob.vertex_groups["UpperChest"].add(lone, 1.0, "REPLACE")
    names = [k for k in list(pv.KEYS_BODY) + list(pv.KEYS_SEX["f"]) if k in kb and k not in BUST_KEYS + ("Bust_Big", "Bust_Lift")]
    rig.data.pose_position = "REST"
    fp.bind_keys(ob, body, names)
    rig.data.pose_position = "POSE"
    fp.smooth_keys(ob, names=names)
    for n in BUST_KEYS:
        k = ob.shape_key_add(name=n, from_mix=False)
        k.data.foreach_set("co", shapes[n].ravel())
        k.value = 0.0
    ob["rareza"] = RARITY
    print("%s: %d verts, %d faces, %d to UpperChest" % (NAME, len(me.vertices), len(me.polygons), len(lone)))
    return ob


def set_bar(body, ob, w):
    """w: {key: weight} on body and piece."""
    for o in (body, ob):
        for k in o.data.shape_keys.key_blocks[1:]:
            k.value = w.get(k.name, 0.0)
    bpy.context.view_layer.update()


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    tiles = os.path.join(ap.OUT, "_tiles_venda")
    os.makedirs(tiles, exist_ok=True)
    pg.reset_pose(rig)
    fp.arms_down(rig, 1.0)
    rows = []
    # bar 35 = Bust_15 0.44 + Bust_35 0.56 (HumanBody.ApplyBust: 45.4 mm between 34.9 and 53.5)
    for lab, w in (("venda, busto 35", {"Bust_15": 0.44, "Bust_35": 0.56}), ("venda, busto base", {})):
        set_bar(body, ob, w)
        rows.append([ap.tile(rig, rz, "%s %s" % (lab, v), os.path.join(tiles, "%s%d.png" % (lab[-4:], i)), 1.24, 0.62)
                     for i, (v, rz) in enumerate((("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)))])
    pg.stitch(rows, SHEET)


def main(args):
    body, rig = pg.open_sex("f")
    ob = build(body, rig)
    if "nosheet" not in args:
        sheet(body, rig, ob)
    if "export" in args:
        for o in [o for o in bpy.data.objects if o.type == "MESH" and o.name not in (NAME, "humano_f")]:
            bpy.data.objects.remove(o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
        import gotica_casco as gc     # its export keeps custom props (rareza)
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        gc.export(rig, [ob], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
