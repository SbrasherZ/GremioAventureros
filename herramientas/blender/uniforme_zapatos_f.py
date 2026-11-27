"""School uniform shoes for humano_f (loafers), starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md):
VRoid AvatarSample_D's shoes aligned bone by bone (tela_base.import_source), out of the foot skin, weights of the skin
under them, creator keys by Surface Deform; leather upper and a dark sole. Flat: no row in HeavyArmour.HeelBoots. Common.

    blender --background --factory-startup --python uniforme_zapatos_f.py [-- nosheet]

Out: salida/Armaduras/uniforme_zapatos_f.blend, docs/galeria/personajes/uniforme_zapatos_f.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_peto as fp  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402
import tela_base as tb  # noqa: E402

MALE = "hombre" in sys.argv          # the boys' loafers of Sakurada Fumiriya on humano_m
SX = "m" if MALE else "f"
NAME = "uniforme_zapatos_" + SX
RARITY = "Comun"
SHEET = os.path.join(pg.GAL, NAME + ".png")
TILES = os.path.join(ap.OUT, "_tiles_" + NAME)
EASE = 0.004            # m over the foot skin (over the liner)
LINER = dict(top=0.045, ease=0.0015)   # dark liner from the foot skin under the loafer: VRoid's shoe is ~30 loose
                                       # pieces over a foot VRoid deletes, and ours showed through the gaps
SOLE_Z = 0.012          # faces under this are the sole
TOE_ROOM = 0.006        # m past the toe tip
WIDEN = 1.03
LEATHER = dict(at.DECOR_BORDE, col=(0.17, 0.09, 0.05), emit=0.0, src="brown_leather", rep=4.0, nor=1.0, mix=0.3,
               rough=(0.30, 0.55))     # brown loafer (photos: brown or black)
SOLE = dict(LEATHER, col=(0.05, 0.04, 0.035), rough=(0.6, 0.8))


def build(body, rig):
    tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "Sakurada Fumiriya.vrm" if MALE else "AvatarSample_D.vrm")
    tb.SRC_MAT = "Shoes"
    g, _, _ = tb.import_source(rig)
    g.name = g.data.name = NAME
    me = g.data
    kb = body.data.shape_keys.key_blocks
    P0 = np.array([v.co for v in kb[0].data])
    body.data.calc_loop_triangles()
    T = np.array([t.vertices[:] for t in body.data.loop_triangles])
    X = np.array([v.co for v in me.vertices])
    # VRoid's foot is shorter than humano_f's (toes 4 mm through the tip): each shoe stretched from its heel to the
    # foot's length + TOE_ROOM, and a little wider; then only the outer faces go out of the skin (the inner rim and
    # insole pushed out along the skin normal stuck through the upper as skin-coloured slits)
    gi = {g.name: g.index for g in body.vertex_groups}
    for side, sg in (("Left", 1), ("Right", -1)):
        foot = P0[[sum(x.weight for x in v.groups if x.group in (gi[side + "Foot"], gi[side + "Toes"])) > 0.5
                   for v in body.data.vertices]]
        m = X[:, 0] * sg > 0
        heel, toe = X[m, 1].max(), X[m, 1].min()
        sy = (heel - (foot[:, 1].min() - TOE_ROOM)) / (heel - toe)
        cx = X[m, 0].mean()
        X[m, 1] = heel + (X[m, 1] - heel) * sy
        X[m, 0] = cx + (X[m, 0] - cx) * WIDEN
        print("%s: zapato %.3f de largo, estirado x%.3f" % (side, heel - toe, sy))
    tri, bary, d = tb.bary_bind(X, P0, T)
    N = (tb.vnormals(P0, T)[tri] * bary[:, :, None]).sum(1)
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
    me.vertices.foreach_set("co", X.ravel())
    me.update()
    SN = np.array([v.normal for v in me.vertices])
    k = (d < EASE) & ((SN * N).sum(1) > 0.3)
    X[k] += N[k] * (EASE - d[k])[:, None]
    X[:, 2] = np.maximum(X[:, 2], 0.0)       # the sole on the floor
    me.vertices.foreach_set("co", X.ravel())
    print("zapatos: %d vertices, %d fuera de la piel (max %.1f mm), suela z min %.4f" % (
        len(X), k.sum(), 1000 * max(0.0, (EASE - d).max()), X[:, 2].min()))
    # weights: the skin under each vertex, at most 4 bones (book §6)
    g.vertex_groups.clear()
    for vg in body.vertex_groups:
        g.vertex_groups.new(name=vg.name)
    BW = np.zeros((len(P0), len(body.vertex_groups)))
    for v in body.data.vertices:
        for x in v.groups:
            BW[v.index, x.group] = x.weight
    W = (BW[tri] * bary[:, :, None]).sum(1)
    np.put_along_axis(W, np.argsort(W, 1)[:, :-tb.MAX_BONES], 0.0, 1)
    W[W < 1e-3] = 0.0
    W /= np.maximum(W.sum(1), 1e-9)[:, None]
    for j, vg in enumerate(g.vertex_groups):
        for i in np.where(W[:, j] > 0)[0]:
            vg.add([int(i)], float(W[i, j]), "REPLACE")
    for vg in [vg for vg in g.vertex_groups if not np.any(W[:, vg.index] > 0)]:
        g.vertex_groups.remove(vg)
    print("huesos de los zapatos: %s" % sorted(vg.name for vg in g.vertex_groups))
    me.materials.clear()
    me.materials.append(pp.pbr_mat("uniforme_zapatos", LEATHER))
    me.materials.append(pp.pbr_mat("uniforme_zapatos_suela", SOLE))
    for p in me.polygons:
        p.use_smooth = True
        p.material_index = 1 if p.center.z < SOLE_Z else 0
    pp.world_uv(g)
    g.parent = rig
    g.modifiers.new("Armature", "ARMATURE").object = rig
    skip = set(tb.CHAIN) | set(pv.NIPPLE_KEYS.values()) | {"Bust_Big", "Bust_Lift"}
    names = [k.name for k in kb[1:] if k.name not in skip]
    tb.bary_keys(g, body, names)
    liner(body, rig, g, names)
    g["rareza"] = RARITY
    lone = sum(1 for v in me.vertices if not v.groups)
    assert lone == 0, "%d unweighted shoe verts" % lone
    return g


def liner(body, rig, shoe, names):
    """The body's own foot skin under LINER['top'], LINER['ease'] out (body weights), in the sole material, joined
    into the shoes with the same keys."""
    me = body.data.copy()
    ob = bpy.data.objects.new("forro", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    skin = next(i for i, m in enumerate(me.materials) if m and m.name.split(".")[0].endswith("Body_00_SKIN"))
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(v.co.z < LINER["top"] * tb.ZK + 0.03 for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, LINER["top"] * tb.ZK), plane_no=(0, 0, -1), clear_inner=True)
    bm.normal_update()
    for v in bm.verts:
        v.co += v.normal * LINER["ease"]
        v.co.z = max(v.co.z, 0.0)
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    for m in shoe.data.materials:
        me.materials.append(m)
    me.polygons.foreach_set("material_index", [1] * len(me.polygons))
    for vg in [vg for vg in ob.vertex_groups if vg.name not in shoe.vertex_groups]:
        ob.vertex_groups.remove(vg)
    me.uv_layers.new(name=shoe.data.uv_layers[0].name) if not me.uv_layers else None
    tb.bary_keys(ob, body, names)
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (shoe, ob))
    bpy.context.view_layer.objects.active = shoe
    with bpy.context.temp_override(active_object=shoe, object=shoe, selected_objects=[shoe, ob],
                                   selected_editable_objects=[shoe, ob]):
        r = bpy.ops.object.join()
    print("forro: unido (%s), zapatos %d vertices" % (r, len(shoe.data.vertices)))


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    tiles = []
    for i, (lab, rz, fn) in enumerate((("frente", 0, pg.pose_arms_down), ("tres cuartos", -35, pg.pose_arms_down),
                                       ("perfil", -90, pg.pose_arms_down), ("paso", -70, al.pose_walk))):
        pg.reset_pose(rig)
        fn(rig, tb.kpose())
        tiles.append(ap.tile(rig, rz, lab, os.path.join(TILES, "t%d.png" % i), 0.10, 0.36))
    pg.stitch([tiles], SHEET)
    pg.reset_pose(rig)


def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    if MALE:
        tb.use_male()
    body, rig = pg.open_sex(SX)
    ob = build(body, rig)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    for lab, fn in (("de pie", pg.pose_arms_down), ("paso", al.pose_walk)):
        pg.reset_pose(rig)
        fn(rig, tb.kpose())
        print("MEDIDA %-8s zapatos dentro del cuerpo: %d" % (lab, al.poke_bare(body, ob)))
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, ob)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
