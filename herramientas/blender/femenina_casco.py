"""Heavy armour helmet for the female VRoid body (humano_f, 1.70 m): casco_f, the kit's open burgonet
(bowl, brow band, peak, comb, cheek pieces, neck guard) on the female head, a little lighter and finer.

    blender --background --factory-startup --python femenina_casco.py [-- nosheet novar export]

Built on armadura_casco without editing it: its plates read the module globals at call time, so this
script points ac.HEAD_C at the measured female skull centre and passes its own style and name. Only what
hard-codes the male (kit file, names, hair files, sheet frames) is copied here.
Rigid: 100 % Head, no body keys. Hair is squashed inside (ac.squash_hair, the Unity rule).
Needs salida/Armaduras/brazos_f.blend (femenina_brazos.py: the whole female kit).
Out: salida/Armaduras/casco_kit_f.blend, casco_f.blend/.fbx with `export`,
docs/galeria/personajes/femenina_casco.png and femenina_casco_variantes.png.
"""
import math
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, tree, poke, outlines)
import armadura_casco as ac  # noqa: E402  (build, measure, squash_hair, CASCO, COMBS, CHEEKS)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import femenina_peto as fp  # noqa: E402  (NAME; female arms-down pose)
import femenina_piernas as fl  # noqa: E402  (heel, heel_lift, FULL)
import gotica_casco as gc  # noqa: E402  (skin_poke, head_poses)
import personajes_galeria as pg  # noqa: E402

D2R = math.pi / 180
KIT_BLEND = os.path.join(ap.OUT, "brazos_f.blend")
ALL_BLEND = os.path.join(ap.OUT, "casco_kit_f.blend")
NAME = "casco_f"
BODY, RIG = "humano_f", "humano_f_rig"
KIT_NAMES = ("hombreras_f", "coderas_f", "brazales_f", "pantalon_f", "faldar_f", "rodilleras_f", "grebas_f")
SHEET = os.path.join(pg.GAL, "femenina_casco.png")
SHEET_VAR = os.path.join(pg.GAL, "femenina_casco_variantes.png")
HAIRS = ("lacio_largo", "coletas", "trenzas")

# Skull centre, measured (log "head"): the male rule Head + (Head - Neck) gives (0, 0.028, 1.554) here, but the
# female head is taller over the eyes (top 0.144 against sides 0.095; the male 0.119 / 0.095). Same relation
# to the eyes as the male (eye top + 1.7 cm, eye y + 8.7 cm): front 0.104, side 0.097, back 0.119, top 0.124,
# the male 0.103 / 0.095 / 0.116 / 0.119, so the male numbers fit as they are.
HEAD_C = Vector((0.0, 0.033, 1.575))

# The kit burgonet, slightly lighter: thinner plate, lower and finer comb, shorter peak, slimmer cheek pieces
# that stop higher (the eyes and cheeks of the female face are bigger and lower: e -32 against -29).
CASCO = dict(
    ac.CASCO,
    thick=0.0045,
    band_rivets=12,
    peak=0.032, peak_point=0.012, peak_tilt=20,
    comb_h=0.018, comb_w=0.013,
    cheek_t=(52, 112), cheek_low=-54, cheek_front_low=-40, cheek_back_low=-28,
    flare=0.020,
)
EAR_T = (85 * D2R, 125 * D2R)     # ear zone for the inward rays (|t|, e)
EAR_E = (-35 * D2R, 0.0)
EAR_BLUR = 2                         # blur half width (map cells: 4 deg in t, 3 in e)
HEAD_VIEW = (1.55, 0.52)    # pivot z, ortho of the head close-ups
VIEWS = (("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180))
HAIR_COL = ac.HAIR_COL


def variant(seed):
    """ac.variant ranges, a little finer on the comb and peak, at most 2 lames (same type: the Common iron base)."""
    r = random.Random(seed)
    j = lambda v, a: v + r.uniform(-a, a)  # noqa: E731
    s = dict(CASCO)
    s["comb"] = r.choice(ac.COMBS + ("single",))
    s["comb_h"] = r.uniform(0.010, 0.032)
    s["cheeks"] = r.choice(ac.CHEEKS + ("big",))
    s["peak"] = r.choice((0.0, r.uniform(0.018, 0.042)))
    s["peak_point"] = r.choice((0.0, 0.008, 0.016))
    s["peak_tilt"] = j(18, 8)
    s["lames"] = r.choice((1, 2))    # 3 lames reach the gorget with the head back 20 deg: 64-97 verts inside the peto (2: ~20)
    s["flare"] = r.uniform(0.010, 0.022)
    s["band"] = r.choice((0, 7, 10))
    s["edge"] = tuple((a, j(b, 3)) for a, b in CASCO["edge"])
    return s


# ------------------------------------------------------------------ measuring and checks

def measure_head(body):
    """ac.measure plus the ears: rays from the centre hit the side of the head first and never see the ear,
    a flap at t 102-108 deg, e -9 to -23, out to 0.124 from the centre (the cover there: 0.100), so 46 cheek
    vertices sat in it. Rays from outside inward over the ear zone (EAR_T, EAR_E) give its outer face; the map
    takes the larger of the two, blurred so the plates bulge smoothly over the ear."""
    C = ac.measure(body)
    bvh = ab.tree(body, ac.head_faces(body))
    outer = np.zeros_like(C.R)
    for i, e in enumerate(C.zs):
        for j, t in enumerate(C.ts):
            if EAR_T[0] <= abs(t) <= EAR_T[1] and EAR_E[0] <= e <= EAR_E[1]:
                d = ac.direction(t, e)
                hit = bvh.ray_cast(HEAD_C + d * ac.RAY_LIM, -d, ac.RAY_LIM)
                if hit[0] is not None:
                    outer[i, j] = ac.RAY_LIM - hit[3]
    bulge = ab.blur(ab.blur(np.maximum(outer, C.R), EAR_BLUR, 1, True), EAR_BLUR, 0, False)
    print("ear: outer max %.3f, cover max there %.3f" % (outer.max(), C.R[outer > 0].max()))
    C.R = np.maximum(C.R, np.maximum(bulge, outer))
    print("head centre %s; bone rule Head + (Head - Neck) = %s" % (tuple(round(x, 3) for x in HEAD_C), tuple(
        round(x, 3) for x in (lambda h, n: h + (h - n))(*(bpy.data.objects[RIG].data.bones[b].head_local
                                                          for b in ("Head", "Neck"))))))
    print("head radii " + " ".join("t%d/e%d %.3f" % (t, e, C.r(t * D2R, e * D2R)) for t, e in
                                   ((0, 0), (90, 0), (180, 0), (0, 90), (0, 45), (180, 45), (90, 45),
                                    (0, -20), (45, -20), (90, -30), (180, -30))))
    return C


def report(body, peto, rig, ob, label):
    for lab, fn in gc.head_poses(rig):
        pg.reset_pose(rig)
        fn()
        bad = gc.skin_poke(body, ob)
        where = (" z %.3f..%.3f y %.3f..%.3f" % (min(p.z for p in bad), max(p.z for p in bad),
                                                 min(p.y for p in bad), max(p.y for p in bad))) if bad else ""
        print("poke %-8s %-12s inside skin %d%s, inside peto %d (of %d)" % (
            label, lab, len(bad), where, ab.poke(peto, ob)[0], len(ob.data.vertices)))
    pg.reset_pose(rig)


def rigid_hair(style, rig):
    """ac.load_hair for the female files (pelo_<style>_f.fbx), 100 % Head for the sheets (gc.rigid_hair)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.join(ac.HAIR_DIR, "pelo_%s_f.fbx" % style))
    new = [o for o in bpy.data.objects if o not in before]
    hair = next(o for o in new if o.type == "MESH")
    hair.parent = None
    hair.matrix_world = Matrix.Identity(4)
    hair.data.transform(Matrix.Rotation(math.pi, 4, "Z"))    # the FBX faces Unity's front (+Y here): turn back
    for m in hair.data.materials:
        bsdf = next(n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED")
        for lk in list(bsdf.inputs["Base Color"].links):
            m.node_tree.links.remove(lk)
        bsdf.inputs["Base Color"].default_value = HAIR_COL
    for o in new:
        if o is not hair:
            bpy.data.objects.remove(o)
    hair.modifiers.clear()
    hair.vertex_groups.clear()
    hair.vertex_groups.new(name="Head").add(range(len(hair.data.vertices)), 1.0, "REPLACE")
    hair.modifiers.new("Armature", "ARMATURE").object = rig
    hair.parent = rig
    ys = [v.co.y for v in hair.data.vertices]
    print("hair %s: y %.3f..%.3f (head centre y %.3f)" % (style, min(ys), max(ys), HEAD_C.y))
    return hair


# ------------------------------------------------------------------ sheets

def sheet(body, rig, scene, helmet, tiles):
    """Row 1: the helmet alone (four views) and the whole kit worn; rows 2-4: one hair style each, four views."""
    os.makedirs(tiles, exist_ok=True)
    pg.reset_pose(rig)
    for o in scene:
        o.hide_render = True
    mods = ab.outlines([helmet])
    row1 = [ap.tile(rig, rz, "casco %s" % lab, os.path.join(tiles, "a%d.png" % i), *HEAD_VIEW)
            for i, (lab, rz) in enumerate(VIEWS)]
    ab.drop_outlines(mods)
    for o in scene:
        o.hide_render = False
    hair = rigid_hair(HAIRS[0], rig)
    ac.squash_hair(hair, helmet, plate=bpy.data.objects[fp.NAME])
    mods = ab.outlines(scene + [helmet, hair])
    pg.pose_arms_down(rig, 1.0)
    fl.heel(rig)
    row1.append(ap.tile(rig, -30, "puesta, kit entero", os.path.join(tiles, "a9.png"), *fl.FULL))
    pg.reset_pose(rig)
    ab.drop_outlines(mods)
    bpy.data.objects.remove(hair)
    rows = [row1]
    for k, style in enumerate(HAIRS):
        hair = rigid_hair(style, rig)
        before = [v.co.copy() for v in hair.data.vertices]
        ac.squash_hair(hair, helmet, plate=bpy.data.objects[fp.NAME])
        moved = sum(1 for v, b in zip(hair.data.vertices, before) if (v.co - b).length > 1e-6)
        print("hair %s: %d of %d verts squashed inside" % (style, moved, len(before)))
        mods = ab.outlines([body, helmet, hair] + scene[1:])
        rows.append([ap.tile(rig, rz, "pelo %s, %s" % (style, lab), os.path.join(tiles, "h%d%d.png" % (k, i)),
                             *HEAD_VIEW) for i, (lab, rz) in enumerate(VIEWS)])
        ab.drop_outlines(mods)
        bpy.data.objects.remove(hair)
    pg.stitch(rows, SHEET)


def variants_sheet(body, peto, rig, mats, base, C, tiles, seeds=range(1, 9)):
    os.makedirs(tiles, exist_ok=True)
    base.hide_render = True
    rows = [[], []]
    for i, sd in enumerate(seeds):
        ac.HEAD_C = HEAD_C
        ob = ac.build(body, rig, mats, variant(sd), "%s_v%d" % (NAME, sd), C)
        print("var %d: inside peto (head back 20) %d" % (sd, (pg.rotw(rig, "Head", (1, 0, 0), -20),
                                                               ab.poke(peto, ob)[0])[1]))
        pg.reset_pose(rig)
        mods = ab.outlines([body, ob, peto])
        rows[i // 4].append(ap.tile(rig, -35, "variante %d" % sd, os.path.join(tiles, "v%d.png" % sd), *HEAD_VIEW))
        ab.drop_outlines(mods)
        bpy.data.objects.remove(ob)
    base.hide_render = False
    pg.stitch(rows, SHEET_VAR)


# ------------------------------------------------------------------ main

def main(args):
    bpy.ops.wm.open_mainfile(filepath=KIT_BLEND)
    for o in bpy.data.objects:      # a selected body gets its UVs remapped by world_uv (book, 2026-11-22)
        o.select_set(False)
    ob = bpy.data.objects
    body, rig, peto = ob[BODY], ob[RIG], ob[fp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    body.hide_render = False
    scene = [body, peto] + [ob[n] for n in KIT_NAMES]
    mats = list(peto.data.materials[:3])
    fl.heel_lift(body, rig)
    ac.HEAD_C = HEAD_C              # every ac plate, the head cover and squash_hair read it at call time
    C = measure_head(body)
    helmet = ac.build(body, rig, mats, CASCO, NAME, C)
    report(body, peto, rig, helmet, "base")
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    if "nosheet" not in args:
        sheet(body, rig, scene, helmet, os.path.join(ap.OUT, "_tiles_fem_casco"))
    if "novar" not in args:
        variants_sheet(body, peto, rig, mats, helmet, C, os.path.join(ap.OUT, "_tiles_fem_casco_var"))
    if "export" in args:
        bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
        for o in list(bpy.data.objects):
            if o.type == "MESH" and o.name != NAME:
                bpy.data.objects.remove(o)
        bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
        fbx = os.path.join(ap.OUT, NAME + ".fbx")
        ap.export(bpy.data.objects[RIG], [bpy.data.objects[NAME]], fbx)
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
