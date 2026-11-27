"""Heavy armour arm pieces for the female VRoid body (humano_f, 1.70 m): rounder, smaller pauldrons
(hombreras_f) that cover the armpit join of the breastplate, plain articulated couters with no wing
(coderas_f) and slim vambraces on the bare forearm (brazales_f). No shirt: the arms are bare skin.

    blender --background --factory-startup --python femenina_brazos.py [-- nokeys nosheet export]

Built on armadura_brazos (pauldron, finish, mirror, poses, poke) and gotica_brazos (the articulated
couter and the vambrace that tucks under its last lame) without editing them: plain styles (no flutes,
no points, no cusps). Female keys via femenina_peto.copy_keys, arms down at 18 deg (femenina_peto),
heel pose and sitting from femenina_piernas.
Needs salida/Armaduras/piernas_f.blend (femenina_piernas.py).
Out: salida/Armaduras/brazos_f.blend (the whole female kit), {hombreras,coderas,brazales}_f.blend/.fbx
with `export`, docs/galeria/personajes/femenina_brazos.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (pauldron, limb, finish, poke, poses, outlines)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify)
import armadura_piernas as al  # noqa: E402  (poke_bare, pose_fight)
import femenina_peto as fp  # noqa: E402  (copy_keys, arms_down at 18 deg)
import femenina_piernas as fl  # noqa: E402  (heel, heel_lift, pose_sit, FULL)
import gotica_brazos as gb  # noqa: E402  (articulated couter, vambrace under its last lame)
import personajes_galeria as pg  # noqa: E402

SUFFIX = "_f"
PIECES = ("hombreras", "coderas", "brazales")
LEGS_BLEND = os.path.join(ap.OUT, "piernas" + SUFFIX + ".blend")
ALL_BLEND = os.path.join(ap.OUT, "brazos" + SUFFIX + ".blend")
SHEET = os.path.join(pg.GAL, "femenina_brazos.png")
MALE_FOREARM = 0.258        # LowerArm -> Hand head distance of humano_m (book 3): vambrace numbers scale by it

# ------------------------------------------------------------------ styles
# Pauldron: smaller and rounder than the male (stand 0.018, dome 0.020, crest 0.010, 3 lames of 31 deg):
# no crest, closer to the shoulder, a fuller dome; the cap and lames reach further to the front (reach,
# wrap) so the lames hang over the front of the arm root, where the breastplate's armhole shows in guard.
HOMBRERA = dict(
    ab.HOMBRERA,
    ease=0.008, stand=0.012,
    cap=(-14, -6, 50),          # inner edge nearer the arm than the male (-38, -22): past -16 the rays miss the low trapezius and hit the collar (R 0.03 -> 0.12): a fin up the neck
    reach=(86, 52),             # back shorter than the male 60: arms forward, the back lame ends rose into the trapezius
    dome=0.022,
    crest=0.0,
    lames=3, lame_h=38, overlap=10, wrap=3,
    flare=0.009,
    bottom="round", drop=12,
    front_drop=16,              # the whole stack hangs this much lower (deg) toward the front end: covers the arm root
)


def front_bottom(st, _base=ab.bottom_fn):
    """ab.bottom_fn plus a drop that grows toward the front end (ps > 0); the lames follow the cap edge."""
    f, rf, fd = _base(st), st["reach"][0] * ab.D2R, st.get("front_drop", 0) * ab.D2R
    return lambda ps: f(ps) + fd * al.smooth(ps / rf) ** 1.5


ab.bottom_fn = front_bottom     # ab.pauldron looks it up at call time; only this script's pauldrons pass here
# Couter: gotica_brazos' articulated cop + lames, plain (no flutes, points or cusps), sized to the
# thinner female elbow.
CODERA = dict(
    gb.CODERA,
    ease=0.006, thick=0.005,
    cop=(68, 0.0, 70, 0.040),
    point=(0.0, 0.0), flutes=(0, 0.0, 0.0), cusp=0.0,
    dome=0.009,
    lames_up=1, lames_down=1,
    lame_h=0.018, tuck=0.014, overlap=0.009, flare=0.009,
    # bent elbow (author 2026-11-25, taiiku-zuwari: "super separadas"): the first lames reach under the cop what it
    # turns against them (half the flexion: 55 at the 110 deg Elbow key + margin) so no gap opens at the elbow point;
    # thinner lames stacked 1.5 mm apart (the rodillera's numbers) keep the cop 2.5 mm nearer the arm than before
    turn=60, axis_min=0.012, lame_thick=0.0035, seam=0.0015,
)
# Vambrace: slim (ease 0.005 against the male 0.007, plate 4 mm), no keel or flutes, small point toward
# the elbow, no cuff, one strap. Span scaled to the measured forearm in build().
BRAZAL = dict(
    gb.BRAZAL,
    ease=0.005, thick=0.004,
    span=(0.032, 0.235),
    point=0.022, point_at=20, point_w=60, point_exp=1.6,
    flutes=(1, 0.0, 9.0),       # one flute of height 0 = none (gb.vambrace needs a list)
    flare=0.004, crook=0.030,
    straps=(0.125,), strap=(0.012, 0.0025),
    cuff=False,
)
gb.BRAZAL_COLS = 80         # no flutes to keep crisp: fewer columns than the Gothic 120

# sheet frames: pivot z, ortho
ALONE = (1.20, 0.74)
FULL = fl.FULL
SHOULDER_ORTHO = 0.40


# ------------------------------------------------------------------ measuring

def measure_arm(body, rig):
    """Print the bare arm's radius rows (rest pose, from the arm axis) so the pieces can be sized."""
    C = ab.limb(body, rig, "LeftUpperArm", "LeftHand", (-0.22, 0.26))
    b = rig.data.bones
    fore = (b["LeftHand"].head_local - b["LeftLowerArm"].head_local).length
    upper = (b["LeftLowerArm"].head_local - b["LeftUpperArm"].head_local).length
    print("arm: upper %.3f m, forearm %.3f m (male %.3f)" % (upper, fore, MALE_FOREARM))
    for s in np.arange(-0.20, 0.25, 0.04):
        i = int(np.argmin(np.abs(C.zs - s)))
        print("arm radius s %+.2f: min %.4f mean %.4f max %.4f" % (s, C.R[i].min(), C.R[i].mean(), C.R[i].max()))
    return fore


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, keys=True):
    ab.UNDER[:] = []        # bare arms: no shirt under the female plates
    fore = measure_arm(body, rig)
    k = fore / MALE_FOREARM
    br = dict(BRAZAL, span=(BRAZAL["span"][0], BRAZAL["span"][1] * k),
              straps=tuple(s * k for s in BRAZAL["straps"]))
    print("vambrace span %.3f..%.3f (forearm x %.3f)" % (br["span"][0], br["span"][1], k))
    fin = lambda parts, n: ab.finish(parts, n + SUFFIX, body, rig, False)  # noqa: E731  (male keys off)
    out = {}
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)     # fp.arms_down: the pauldron is shaped where it is seen most
    if HOMBRERA:                    # None: kit seed without pauldrons (femenina_variantes)
        out["hombreras"] = fin(ab.pauldron(body, peto, rig, mats, HOMBRERA), "hombreras")
    pg.reset_pose(rig)
    out["coderas"] = fin(gb.couter(body, rig, mats, CODERA), "coderas")
    out["brazales"] = fin(gb.vambrace(body, rig, mats, br), "brazales")
    if keys:
        for o in out.values():
            fp.copy_keys(o, body, rig)
    fl.knee_keys(out["coderas"], rig, prefix="Elbow_")    # after the body keys (copy_keys adds its own Basis)
    for o in out.values():
        lone = sum(1 for v in o.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
        assert lone == 0, "%s: %d unweighted verts" % (o.name, lone)
        print("%s groups: %s" % (o.name, [g.name for g in o.vertex_groups]))
    return out


# ------------------------------------------------------------------ poses and checks

def pose_t(r, k):
    pass


GUARD_ARM = (-55, 10)       # upper arm: forward, out (deg). al.pose_fight's (-45, -18 = in) lays the bare
                            # upper arm across the bust (seen on the bare body): 2.9-3.4 cm into the cup
                            # plate, 287 peto verts inside the arm; elbows out 10 deg: 5


def pose_guard(r, k):
    """al.pose_fight (legs, hips, spine) with the arms redone: elbows out instead of across the bust."""
    al.pose_fight(r, k)
    for sd in ("Left", "Right"):
        for b in ("Shoulder", "UpperArm", "LowerArm"):
            r.pose.bones[sd + b].matrix_basis = Matrix.Identity(4)
    bpy.context.view_layer.update()
    pg.pose_arms_down(r, k)
    for s in (1, -1):
        pg.side(r, s, "UpperArm", (1, 0, 0), GUARD_ARM[0])
        pg.side(r, s, "UpperArm", (0, 0, 1), GUARD_ARM[1])
        pg.side(r, s, "LowerArm", (1, 0, 0), -65)


POSES = [("brazos abajo", pg.pose_arms_down), ("pose T", pose_t), ("brazos adelante", ab.pose_forward),
         ("codo doblado", ab.pose_bent), ("guardia", pose_guard), ("sentada", fl.pose_sit)]


def set_pose(rig, fn):
    pg.reset_pose(rig)
    fn(rig, 1.0)
    fl.heel(rig)


def report(body, peto, objs, label):
    for k, o in objs.items():
        print("poke %-16s %-10s inside body %d (torso only %d), inside peto %d (of %d)" % (
            label, k, ab.poke(body, o)[0], al.poke_bare(body, o), ab.poke(peto, o)[0], len(o.data.vertices)))
    print("poke %-16s brazales inside coderas %d" % (label, ab.poke(objs["coderas"], objs["brazales"])[0]))


def shoulder_tile(rig, rz, lab, path):
    """Close-up of the left shoulder and armpit in the current pose (pivot at the posed shoulder joint)."""
    z = (rig.matrix_world @ rig.pose.bones["LeftUpperArm"].head).z - 0.04
    return ap.tile(rig, rz, lab, path, z, SHOULDER_ORTHO)


def sheet(body, rig, objs, scene_objs, tiles):
    os.makedirs(tiles, exist_ok=True)
    body.hide_render = False
    mods = ab.outlines(scene_objs + list(objs.values()))
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    hidden = [o for o in scene_objs]
    for o in hidden:
        o.hide_render = True
    set_pose(rig, pg.pose_arms_down)
    rows = [[ap.tile(rig, rz, "brazos " + lab, os.path.join(tiles, "a%d.png" % i), *ALONE)
             for i, (lab, rz) in enumerate(views)]]
    for o in hidden:
        o.hide_render = False
    rows.append([ap.tile(rig, rz, "puesto " + lab, os.path.join(tiles, "b%d.png" % i), *FULL)
                 for i, (lab, rz) in enumerate(views)])
    line = []
    for i, (lab, fn, rz) in enumerate([("guardia", pose_guard, -40), ("brazos adelante", ab.pose_forward, -60),
                                       ("codo doblado", ab.pose_bent, -100), ("sentada", fl.pose_sit, -60)]):
        set_pose(rig, fn)
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "c%d.png" % i), *FULL))
    set_pose(rig, pose_guard)
    line.append(shoulder_tile(rig, -90, "hombro en guardia", os.path.join(tiles, "c9.png")))
    rows.append(line)
    pg.stitch(rows, SHEET)
    line = []               # armpit close-ups (check, not a gallery sheet)
    for i, (lab, fn, rz) in enumerate([("guardia", pose_guard, -90), ("guardia", pose_guard, -45),
                                       ("abajo", pg.pose_arms_down, -90), ("abajo", pg.pose_arms_down, -30),
                                       ("sentada", fl.pose_sit, -90), ("adelante", ab.pose_forward, -60)]):
        set_pose(rig, fn)
        line.append(shoulder_tile(rig, rz, "axila " + lab, os.path.join(tiles, "d%d.png" % i)))
    pg.stitch([line[:3], line[3:]], os.path.join(tiles, "axila_cerca.png"))
    pg.reset_pose(rig)
    ab.drop_outlines(mods)


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=LEGS_BLEND)
    for o in bpy.data.objects:      # a selected body gets its UVs remapped by world_uv (book, 2026-11-22)
        o.select_set(False)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    legs = [ob[p + SUFFIX] for p in al.PIECES]
    assert rig.matrix_world == Matrix.Identity(4)
    mats = list(peto.data.materials[:3])
    fl.heel_lift(body, rig)
    objs = build(body, peto, rig, mats, keys="nokeys" not in args)
    bpy.ops.wm.save_as_mainfile(filepath=ALL_BLEND)
    for lab, fn in POSES:
        set_pose(rig, fn)
        report(body, peto, objs, lab)
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, objs, [body, peto] + legs, os.path.join(ap.OUT, "_tiles_fem_brazos"))
    if "export" in args:
        for p in PIECES:
            name = p + SUFFIX
            bpy.ops.wm.open_mainfile(filepath=ALL_BLEND)
            for q in PIECES:
                if q != p:
                    bpy.data.objects.remove(bpy.data.objects[q + SUFFIX])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            ap.export(bpy.data.objects["humano_f_rig"], [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
