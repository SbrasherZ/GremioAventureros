"""Light male musculature keys driven by Strength (humano_m), on top of the creator controls body.

    blender --background --factory-startup --python masculino_leve.py -- [build] [sheet]

The author (2026-11-24) dropped the bodybuilder torso of masculino_musculo.py: the start body is the base model, whose
light musculature is "about 50 %"; more Strength makes it more defined and adds some mass, mostly to the arms.
  Muscle_Def     the relief the base body already has (pecs, abs, ribs) made deeper, plus a soft back (spine groove,
                 trapezius and lat edges, shoulder blades). It amplifies what is there, so it lines up with the texture.
  Strength_Mass  arms: biceps, triceps, deltoid cap, forearm; a little pec, upper back and trapezius slope.
Both go 0..1; Unity drives them with Strength. Same mesh (no subdivision), skeleton and UV as humano_m_controles.
Out: salida/madura/humano_m_leve.blend/.fbx, docs/galeria/personajes/leve_m.png.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_controles as fc  # noqa: E402
import femenina_madura as fm  # noqa: E402
import masculino_musculo as mm  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

fc.configure("m")
SRC = os.path.join(fm.OUT, "humano_m_controles.blend")
BLEND = os.path.join(fm.OUT, "humano_m_leve.blend")
FBX = os.path.join(fm.OUT, "humano_m_leve.fbx")
smooth, gauss = fm.smooth, fm.gauss

# ------------------------------------------------------------------ numbers (m, 1.80 m body, y < 0 is the front)
RELIEF = dict(gain=3.0, fine=10, coarse=40, cap=0.004, neck=0.4, blur=1, deepest=0.012)   # detail = surface minus a 10-round blur, minus its 40-round mean; neck share
# wider than masculino_musculo.BACK: on the back the mesh is ~2 cm between vertices, an 8 mm groove fell between them
BACK = dict(spine=0.011, spine_w=0.016, trap_edge=0.008, lat_edge=0.008, edge_w=0.016, scap=0.015)
# share of the limb radius pushed out at Strength_Mass = 1. The upper arm grows all round (seen from the front a
# forearm wider than the upper arm read as Popeye); outer = brachialis and the triceps' lateral head
ARM = dict(base=0.15, biceps=0.32, biceps_t=0.50, triceps=0.28, triceps_t=0.36, outer=0.15, delt=0.45, delt_t=0.05,
           forearm=0.14, forearm_t=0.28)
TORSO = dict(pec=0.12, back=0.004, trap=0.006)          # Pec_Ref share; upper back and trapezius push (m)


def unique_graph(me, P):
    """VRoid splits vertices on UV seams: blur on one vertex per position so the seam sides see each other."""
    _, inv = np.unique(np.round(P, 5), axis=0, return_inverse=True)
    inv = inv.ravel()
    e = np.empty(len(me.edges) * 2, dtype=np.int64)
    me.edges.foreach_get("vertices", e)
    a, b = inv[e[0::2]], inv[e[1::2]]
    keep = a != b
    return inv, a[keep], b[keep], inv.max() + 1


def blur(V, a, b, n, rounds):
    deg = np.bincount(a, minlength=n) + np.bincount(b, minlength=n)
    for _ in range(rounds):
        acc = np.zeros_like(V)
        np.add.at(acc, a, V[b])
        np.add.at(acc, b, V[a])
        V = 0.5 * V + 0.5 * acc / np.maximum(deg, 1).reshape((-1,) + (1,) * (V.ndim - 1))
    return V


def displacements(obj, arm):
    C = fc.basis_context(obj, arm)
    P, w = C["P"], C["w"]
    x, y, z = P.T
    bones = arm.data.bones
    inv, a, b, n = unique_graph(obj.data, P)
    U = np.zeros((n, 3))
    U[inv] = P
    N0 = np.array([v.normal for v in obj.data.vertices])
    NU = np.zeros((n, 3))
    np.add.at(NU, inv, N0)
    NU /= np.maximum(np.linalg.norm(NU, axis=1), 1e-9)[:, None]
    N = NU[inv]

    head_w = w("Head", "LeftEye", "RightEye")
    hands = w("LeftHand", "RightHand") + sum(w(k) for k in [g.name for g in obj.vertex_groups]
                                             if "Thumb" in k or "Index" in k or "Middle" in k or "Ring" in k or "Little" in k)
    arm_w = w("LeftUpperArm", "RightUpperArm", "LeftLowerArm", "RightLowerArm", "LeftHand", "RightHand")
    D = {}

    # --- Muscle_Def: amplify the relief the base already has (band-pass of the surface along the normal)
    h = np.einsum("ij,ij->i", U - blur(U, a, b, n, RELIEF["fine"]), NU)
    h = h - blur(h, a, b, n, RELIEF["coarse"])
    h = np.clip(h, -RELIEF["cap"], RELIEF["cap"])
    neck_z = bones["Neck"].head_local.z
    zone = ((1 - (1 - RELIEF["neck"]) * smooth((z - neck_z + 0.01) / 0.03)) * smooth((z - 0.98) / 0.04)
            * (1 - smooth((head_w - 0.2) / 0.3)) * (1 - np.clip(hands, 0, 1)))
    rel = RELIEF["gain"] * h[inv] * zone
    mm.BACK = BACK
    back = mm.back_definition(P, N, z, x, bones["UpperChest"].head_local.z, arm_w)
    # the trapezius edge starts on the spine, so there the two grooves added up to a 2 cm trench
    back = N * np.clip(np.einsum("ij,ij->i", back, N), -BACK["spine"], BACK["scap"])[:, None]
    # blurred: unblurred, the outer end of the pec fold dropped to a point at full strength
    dd = mm.blur_along_edges(obj.data, N * rel[:, None], RELIEF["blur"]) + mm.blur_along_edges(obj.data, back, 2)
    # the base already has a spine groove that the relief deepens: together with the new groove it reached 2.2 cm
    D["Muscle_Def"] = N * np.clip(np.einsum("ij,ij->i", dd, N), -RELIEF["deepest"], BACK["scap"])[:, None]

    # --- Strength_Mass: arms with muscle lobes around the bone (rest pose: arms straight out, palms down)
    def limb(name, nxt, prof):
        hd, tl = np.array(bones[name].head_local), np.array(bones[nxt].head_local)
        ax = tl - hd
        t = (P - hd) @ ax / (ax @ ax)
        r = P - (hd + np.clip(t, 0, 1)[:, None] * ax)
        rn = r / np.maximum(np.linalg.norm(r, axis=1), 1e-9)[:, None]
        return w(name)[:, None] * r * prof(t, rn)[:, None]

    def upper(t, rn):
        front, rear, top = np.maximum(-rn[:, 1], 0), np.maximum(rn[:, 1], 0), np.maximum(rn[:, 2] + 0.35, 0) / 1.35
        lobes = (ARM["biceps"] * front ** 1.5 * gauss(t, ARM["biceps_t"], 0.16)
                 + ARM["triceps"] * rear ** 1.5 * gauss(t, ARM["triceps_t"], 0.18)
                 + ARM["outer"] * np.maximum(rn[:, 2], 0) * gauss(t, 0.5, 0.2)) * (1 - smooth((t - 0.78) / 0.15))
        return (ARM["base"] * smooth((t + 0.1) / 0.2) * (1 - smooth((t - 0.95) / 0.1)) + lobes
                + ARM["delt"] * top * gauss(t, ARM["delt_t"], 0.12))

    def lower(t, rn):
        top = np.maximum(rn[:, 2] + 0.5, 0) / 1.5          # extensors and brachioradialis sit on the upper side
        # starts thin at the elbow (a thick elbow joined the biceps into one blob) and tapers to the wrist
        return (ARM["base"] + ARM["forearm"] * (0.6 + 0.4 * top) * gauss(t, ARM["forearm_t"], 0.18)) \
            * smooth((t - 0.02) / 0.15) * (1 - smooth((t - 0.75) / 0.2))

    mass = np.zeros_like(P)
    for s in ("Left", "Right"):
        mass += limb(s + "UpperArm", s + "LowerArm", upper) + limb(s + "LowerArm", s + "Hand", lower)
    # torso: a little pec from the 3D reference, a fuller upper back and trapezius slope; trunk only (lesson b/c)
    own = np.clip(w("Spine", "Chest", "UpperChest", "Neck", "LeftShoulder", "RightShoulder"), 0, 1) * smooth((0.35 - arm_w) / 0.25)
    if os.path.exists(mm.PEC_MAP):
        mass += mm.blur_along_edges(obj.data, mm.pec_from_reference(P, N), 4) * TORSO["pec"] * own[:, None]
    ax_ = np.abs(x)
    chest_z = bones["UpperChest"].head_local.z
    upback = np.exp(-0.5 * (((ax_ - 0.07) / 0.06) ** 2 + ((z - chest_z - 0.03) / 0.07) ** 2)) * smooth((N[:, 1] - 0.2) / 0.4)
    trap =gauss(z, neck_z - 0.02, 0.035) * smooth((ax_ - 0.04) / 0.03) * (1 - smooth((ax_ - 0.15) / 0.04)) * smooth(N[:, 2] / 0.4)
    mass += N * ((TORSO["back"] * upback + TORSO["trap"] * trap) * own)[:, None]
    D["Strength_Mass"] = mm.blur_along_edges(obj.data, mass, 3)

    def weld(d):
        acc = np.zeros((n, 3))
        np.add.at(acc, inv, d)
        return (acc / np.bincount(inv, minlength=n)[:, None])[inv]
    return P, {k: weld(v) for k, v in D.items()}


def build():
    bpy.ops.wm.open_mainfile(filepath=SRC)
    obj, arm = bpy.data.objects["humano_m"], bpy.data.objects["humano_m_rig"]
    for o in bpy.data.objects:
        o.select_set(False)
    P, D = displacements(obj, arm)
    rep = {}
    for name, d in D.items():
        kb = obj.shape_key_add(name=name, from_mix=False)
        kb.data.foreach_set("co", (P + d).ravel())
        kb.value = 0.0
        i = int(np.linalg.norm(d, axis=1).argmax())
        rep[name] = (round(float(np.linalg.norm(d[i]) * 1000), 2), np.round(P[i], 3).tolist())   # mm and where
    print("@@ max displacement (mm):", rep, "vertices:", len(P))
    keys = [k.name for k in obj.data.shape_keys.key_blocks]
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    head_z = arm.data.bones["Head"].head_local.z
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    pv.export(obj, arm, FBX)
    print("@@ check:", pv.verify(FBX, "m", 1.80, keys, "humano_m_piel", head_z))


LEVELS = (("base", {}), ("fuerza media", {"Muscle_Def": 0.5, "Strength_Mass": 0.5}),
          ("fuerza max", {"Muscle_Def": 1.0, "Strength_Mass": 1.0}))


def flex(rig, lab, path):
    """Upper arms out, forearms up: biceps, triceps and deltoid read in the silhouette."""
    pg.reset_pose(rig)
    for s in (1, -1):
        pg.side(rig, s, "LowerArm", (0, 1, 0), -90)
    p = ap.tile(rig, -30, lab + " brazo flexionado", path, 1.47, 1.1)
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    return p


def sheet(out="leve_m.png"):
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(fm.OUT, "_tiles_leve")
    rows = []
    for lab, vals in LEVELS:
        fc.set_values(body, vals)
        tag = lab.replace(" ", "_")
        rows.append([
            ap.tile(rig, 0, lab, os.path.join(tiles, "lv_%s_f.png" % tag), 0.98, 1.95),
            ap.tile(rig, 0, lab + " torso", os.path.join(tiles, "lv_%s_tf.png" % tag), 1.25, 0.85),
            ap.tile(rig, 180, lab + " espalda", os.path.join(tiles, "lv_%s_tb.png" % tag), 1.25, 0.85),
            ap.tile(rig, -35, lab + " 3/4", os.path.join(tiles, "lv_%s_t3.png" % tag), 1.25, 0.85),
            ap.tile(rig, -90, lab + " brazo", os.path.join(tiles, "lv_%s_a.png" % tag), 1.18, 0.95),
            flex(rig, lab, os.path.join(tiles, "lv_%s_x.png" % tag))])
    fc.set_values(body, {})
    pg.stitch(rows, os.path.join(pg.GAL, out))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "build" in args or not args:
        build()
    if "sheet" in args or not args:
        sheet()
