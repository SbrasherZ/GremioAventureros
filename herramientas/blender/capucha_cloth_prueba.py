"""Test of the worn-hood plan (DECISIONES 2026-11-25): the hood as cloth that collides with one sphere per hair joint
(the springs of resortes_<sex>.json, with their radius) and with the body spheres HairSpring.cs uses, like Unity Cloth
with sphere colliders. A small position-based solver stands in for Unity Cloth (Unity projects particles out of its
spheres every step, so a hood that starts crossing the hair still ends outside it; Blender's own collision does not).

    blender --background --factory-startup --python capucha_cloth_prueba.py -- [hombre] style...

Per style: the coat (seed 0) with its worn hood, the hairstyle with its armature, the hood re-settled on the
spheres; prints hood points left inside a sphere and hair points outside the hood near the head; sheet
docs/galeria/personajes/capucha_cloth_<sex>.png (per style: hood worn front, side, back)."""
import json
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import abrigo_mago  # noqa: E402

tb = abrigo_mago.tb
CROWN_PIN = 0.1
TUCK = True       # long hair under the collar goes inside the coat while the hood is up
HAIR_DIR = os.path.join(tb.ap.OUT, "..", "Personajes", "pelos")
# body spheres: HairSpring.cs constants (offsets up / back from the bone, radius), m
BODY = [("Head", 0.10, 0.013, 0.100), ("Neck", 0.028, 0.0, 0.050), ("UpperChest", 0.0, 0.0, 0.100),
        ("Spine", 0.0, 0.0, 0.120)]
CHEST_SIDE = (0.05, 0.06, 0.03, 0.070)      # side offset, up, back, radius
ARM_R, ARM_FRACTIONS = 0.050, (0.0, 0.4, 0.8)
SIM = dict(steps=160, iters=20, dt=1 / 60, gravity=9.8, damping=0.04, stretch=1.0, shear=0.8, bend=1.0,
           margin=0.006,     # m kept between the cloth and a sphere (Unity: cloth thickness)
           max_dist=0.10,    # m a free point may move from where the mesh has it (Unity Cloth: max distance, x 1 - pin;
                             # 0.07 was reached by the 99th percentile)
           hit_scale=1.5,    # (1.3 left long hair showing between the chains over the mantle)    # joint radius x this: the cards are wider than the spring's hit radius
           scalp_pct=95)
if os.environ.get("CAP_STEPS"):
    SIM["steps"] = int(os.environ["CAP_STEPS"])     # the scalp sphere reaches this percentile of the hair above the ears


def tuck(hair_arm, hood, nu, nm):
    """Long hair goes inside the coat under a worn hood: the collar row is held on the coat collar and the hair lies
    outside the coat, so no collision keeps it from crossing. The first joint of each chain under the collar, behind
    the neck, is scaled to nothing (its children with it), so the strand ends there (Unity: localScale 0 on those
    joints while the hood is up). Returns the joints left."""
    Z = np.array([(hood.matrix_world @ hood.data.vertices[(nm - 1) * nu + i].co).z for i in range(nu)])
    cut = float(Z.max())                       # the collar row, highest at the back
    gone = set()
    for pb in hair_arm.pose.bones:
        b = pb.bone
        if not b.name.startswith("HairJoint") or b.name in gone:
            continue
        p = hair_arm.matrix_world @ b.head_local
        if p.z < cut and (not b.parent or b.parent.name not in gone):
            pb.scale = (1e-3, 1e-3, 1e-3)
            gone |= {c.name for c in b.children_recursive} | {b.name}
    bpy.context.view_layer.update()
    print("pelo guardado: %d uniones bajo el cuello (%.3f)" % (len(gone), cut))
    return gone


def spheres(rig, hair_arm, style, hair_meshes=(), sk=SIM, gone=()):
    """(centres, radii): body spheres off the body rig plus one per hair joint (its group's hitRadius)."""
    bone = lambda n: np.array(rig.matrix_world @ rig.pose.bones[n].head)      # posed: arms down
    out = []
    for n, up, back, r in BODY:
        out.append((bone(n) + np.array([0, back, up]), r))
    sx, up, back, r = CHEST_SIDE
    for s in (-1, 1):
        out.append((bone("UpperChest") + np.array([s * sx, back, up]), r))
    for side in ("Left", "Right"):
        a, b = bone(side + "UpperArm"), bone(side + "LowerArm")
        out += [(a + (b - a) * f, ARM_R) for f in ARM_FRACTIONS]
    groups = json.load(open(os.path.join(HAIR_DIR, style, "resortes_%s.json" % tb.SEX)))["groups"]
    radius = {}
    for g in groups:
        stack = list(g["roots"])
        while stack:
            n = stack.pop()
            if n in hair_arm.data.bones:
                radius[n] = g["hitRadius"]
                stack += [c.name for c in hair_arm.data.bones[n].children]
    for b in hair_arm.data.bones:
        if b.name.startswith("HairJoint") and b.name not in gone:
            out.append((np.array(hair_arm.matrix_world @ b.head_local), radius.get(b.name, 0.02) * sk["hit_scale"]))
    # the hair cap over the skull: a sphere round the head sphere's centre out to most of the hair above the ears
    # (Unity: measured once from the hair mesh when the hood goes on)
    c0, _ = out[0]
    dg = bpy.context.evaluated_depsgraph_get()
    pts = []
    for o in hair_meshes:
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        pts += [np.array(o.matrix_world @ v.co) for v in me.vertices]
        ev.to_mesh_clear()
    if pts:
        P = np.array(pts)
        P = P[P[:, 2] > c0[2] - 0.03]
        out.append((c0, float(np.percentile(np.linalg.norm(P - c0, axis=1), sk["scalp_pct"]))))
        print("cuero cabelludo con pelo: radio %.3f" % out[-1][1])
    C = np.array([c for c, _ in out])
    R = np.array([r for _, r in out])
    # capsules along each chain, joint to joint (Unity Cloth takes capsules too): spheres alone left gaps along the
    # long strands where the mantle dropped onto the hair
    caps = []
    for b in hair_arm.data.bones:
        if b.name.startswith("HairJoint") and b.parent and b.parent.name.startswith("HairJoint") and b.name not in gone:
            r = min(radius.get(b.name, 0.02), radius.get(b.parent.name, 0.02)) * sk["hit_scale"]
            caps.append((np.array(hair_arm.matrix_world @ b.parent.head_local), np.array(hair_arm.matrix_world @ b.head_local), r))
    A = np.array([a for a, _, _ in caps]).reshape(-1, 3)
    B = np.array([b for _, b, _ in caps]).reshape(-1, 3)
    RC = np.array([r for _, _, r in caps])
    print("capsulas del pelo: %d" % len(caps))
    return C, R, (A, B, RC)


def constraints(me, nu, sewn_from=-1):
    """Distance constraints (i, j, rest, kind) from the grid: edges, quad diagonals, every other point (bending)."""
    P = np.array([v.co for v in me.vertices])
    n = len(P)
    nv = n // nu
    pairs = {"stretch": [], "shear": [], "bend": []}
    idx = lambda j, i: j * nu + i
    for j in range(nv):
        for i in range(nu):
            if i + 1 < nu:
                pairs["stretch"].append((idx(j, i), idx(j, i + 1)))
            if j + 1 < nv:
                pairs["stretch"].append((idx(j, i), idx(j + 1, i)))
            if i + 1 < nu and j + 1 < nv:
                pairs["shear"] += [(idx(j, i), idx(j + 1, i + 1)), (idx(j, i + 1), idx(j + 1, i))]
            if i + 2 < nu:
                pairs["bend"].append((idx(j, i), idx(j, i + 2)))
            if j + 2 < nv:
                pairs["bend"].append((idx(j, i), idx(j + 2, i)))
    if sewn_from >= 0:
        pairs["stretch"] += [(idx(j, 0), idx(j, nu - 1)) for j in range(sewn_from, nv)]
    out = {}
    for k, L in pairs.items():
        a = np.array(L)
        out[k] = (a[:, 0], a[:, 1], np.linalg.norm(P[a[:, 0]] - P[a[:, 1]], axis=1))
    return out


def welds(X0, tol=1e-4):
    """Groups of points at one place in the mesh (the sewn crown, the pole): Unity Cloth simulates them as one."""
    from mathutils.kdtree import KDTree
    kd = KDTree(len(X0))
    for i, p in enumerate(X0):
        kd.insert(p, i)
    kd.balance()
    seen, groups = set(), []
    for i, p in enumerate(X0):
        if i in seen:
            continue
        g = [j for _, j, _ in kd.find_range(p, tol)]
        seen |= set(g)
        if len(g) > 1:
            groups.append(np.array(g))
    return groups


def solve(X0, pin, cons, C, R, caps=None, sk=SIM):
    """Position-based cloth: gravity, distance constraints, pins pulled to rest, points pushed out of the spheres."""
    assert np.isfinite(X0).all(), "the hood came in with NaN"
    X = X0.copy()
    prev = X.copy()
    # Jacobi: every constraint corrects at once, so a point's corrections are averaged (summed they overshot and the
    # solve blew up)
    cnt = np.zeros(len(X))
    for a, b, _ in cons.values():
        np.add.at(cnt, a, 1)
        np.add.at(cnt, b, 1)
    relax = (1.5 / np.maximum(cnt, 1))[:, None]
    weld = welds(X0)
    g = np.array([0, 0, -sk["gravity"]]) * sk["dt"] ** 2
    free = 1.0 - pin
    for _ in range(sk["steps"]):
        v = (X - prev) * (1 - sk["damping"])
        prev = X.copy()
        X = X + (v + g) * free[:, None]
        for _ in range(sk["iters"]):
            for kind, (a, b, rest) in cons.items():
                d = X[b] - X[a]
                L = np.linalg.norm(d, axis=1) + 1e-9
                wa, wb = free[a], free[b]
                w = wa + wb
                w = np.where(w > 1e-6, w, np.inf)                   # both held: no correction (0 / 0 gave NaN)
                corr = (d * ((L - rest) / L / w)[:, None]) * sk[kind]
                dX = np.zeros_like(X)
                np.add.at(dX, a, corr * wa[:, None])
                np.add.at(dX, b, -corr * wb[:, None])
                X += dX * relax
            D = X[:, None, :] - C[None, :, :]                       # push out of every sphere
            dist = np.linalg.norm(D, axis=2) + 1e-9
            pen = (R[None, :] + sk["margin"]) - dist
            hit = pen > 0
            if hit.any():
                # out of the deepest sphere only: summed, two overlapping spheres either side of the back centre
                # pushed the columns there past each other and the cloth turned over in a strip (the lining line)
                k = np.argmax(np.where(hit, pen, -1), axis=1)
                rows = np.arange(len(X))
                p = np.where(hit[rows, k], pen[rows, k], 0)
                X += (D[rows, k] / dist[rows, k][:, None]) * (p * free)[:, None]
            if caps is not None and len(caps[0]):
                A, B, RC = caps
                AB = B - A
                t = np.clip(np.einsum("nmk,mk->nm", X[:, None, :] - A[None], AB) / np.maximum((AB * AB).sum(1), 1e-12),
                            0, 1)
                D = X[:, None, :] - (A[None] + t[..., None] * AB[None])
                dist = np.linalg.norm(D, axis=2) + 1e-9
                pen = (RC[None, :] + sk["margin"]) - dist
                hit = pen > 0
                if hit.any():
                    # the deepest capsule per point only (summing overlapping capsules pushed twice)
                    k = np.argmax(np.where(hit, pen, -1), axis=1)
                    rows = np.arange(len(X))
                    p = np.where(hit[rows, k], pen[rows, k], 0)
                    X += (D[rows, k] / dist[rows, k][:, None]) * (p * free)[:, None]
            for grp in weld:
                X[grp] = X[grp].mean(0)
            d = X - X0                                         # Unity Cloth's max distance: no sliding off
            L = np.linalg.norm(d, axis=1)
            md = sk["max_dist"] * free
            over = L > md
            X[over] = X0[over] + d[over] * (md[over] / np.maximum(L[over], 1e-9))[:, None]
    return X


def unfold(X, X0, nu, nv, C, R, passes=60, margin=SIM["margin"]):
    """This little solver buckles near the hood's point (it folds there with no hair at all: the rows meet in a pole
    and Jacobi steps cross short columns); Unity's solver has proper bending. Quads turned over are smoothed with
    their neighbours (and kept out of the spheres) until none is left."""
    G = X.reshape(nv, nu, 3).copy()
    G0 = X0.reshape(nv, nu, 3)
    for it in range(passes):
        n0 = np.cross(G0[1:, 1:] - G0[:-1, :-1], G0[1:, :-1] - G0[:-1, 1:])
        n1 = np.cross(G[1:, 1:] - G[:-1, :-1], G[1:, :-1] - G[:-1, 1:])
        bad = (n0 * n1).sum(-1) < 0
        if not bad.any():
            break
        m = np.zeros((nv, nu), bool)
        jj, ii = np.where(bad)
        for dj in (0, 1):
            for di in (0, 1):
                m[jj + dj, ii + di] = True
        m = m | np.roll(m, 1, 0) | np.roll(m, -1, 0) | np.roll(m, 1, 1) | np.roll(m, -1, 1)
        m[0] = False                                   # the collar row stays
        L = G.copy()
        L[1:-1, 1:-1] = (G[1:-1, :-2] + G[1:-1, 2:] + G[:-2, 1:-1] + G[2:, 1:-1]) / 4
        G[m] = G[m] * 0.5 + L[m] * 0.5
        P = G.reshape(-1, 3)
        D = P[:, None] - C[None]
        dist = np.linalg.norm(D, axis=2) + 1e-9
        pen = (R[None] + margin) - dist
        k = np.argmax(pen, axis=1)
        r = np.arange(len(P))
        out = pen[r, k] > 0
        P[out] += D[r, k][out] / dist[r, k][out][:, None] * pen[r, k][out][:, None]
        G = P.reshape(nv, nu, 3)
    print("desdoblado: %d pasadas, quedan %d caras dadas vuelta" % (it + 1, int(bad.sum())))
    return G.reshape(-1, 3)


def hood_pins(nu, nv, nm):
    """The same holds as adornos.hood_up: collar rows strong to weak, the face edge, a little the crown."""
    pin = np.zeros(nu * nv)
    for j in range(nm):
        pin[j * nu:(j + 1) * nu] = 0.25 + 0.75 * j / (nm - 1)
    for j in range(nm, nv):
        v = (j - nm) / max(nv - 1 - nm, 1)
        for i in (0, 1, 2, nu - 3, nu - 2, nu - 1):
            pin[j * nu + i] = max(pin[j * nu + i], 0.7)
        # the crown barely held (0.45 as in the build kept the back centre down while the hair pushed the sides out:
        # a fold that showed the lining down the back); the max distance already stops it sliding off
        pin[j * nu:(j + 1) * nu] = np.maximum(pin[j * nu:(j + 1) * nu], CROWN_PIN * tb.smoothstep(0.7, 1.0, v))
    return pin


def poke(hair_meshes, hood, head):
    """Hair points that cross the hood: behind the face (the opening lets the front hair out), above the hood's hem,
    within 5 cm of the hood and on its outer side."""
    from mathutils.bvhtree import BVHTree
    dg = bpy.context.evaluated_depsgraph_get()
    bvh = BVHTree.FromObject(hood, dg)
    out = total = 0
    hem = min((hood.matrix_world @ v.co).z for v in hood.data.vertices) + 0.01
    for o in hair_meshes:
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        for v in me.vertices:
            p = o.matrix_world @ v.co
            if p.z < hem or p.y < head[1] - 0.02:
                continue
            total += 1
            loc, nrm, _, d = bvh.find_nearest(p)
            if loc is not None and d < 0.05 and (p - loc).dot(nrm) > 0.002:
                out += 1
        ev.to_mesh_clear()
    return out, total


def run(style, male):
    abrigo_mago.setup(0, male)
    body, rig = tb.pg.open_sex(tb.SEX)
    ob = tb.build(body, rig, tb.ST, keys=False)
    tb.POST(body, rig, ob)
    abrigo_mago.paint_civil(body)
    before = set(bpy.data.objects)
    abrigo_mago.sheet_hair(body, style)
    new = [o for o in bpy.data.objects if o not in before]
    bpy.context.view_layer.update()
    hair_arm = next(o for o in new if o.type == "ARMATURE")
    hair_meshes = [o for o in new if o.type == "MESH"]
    body.hide_render = False
    tb.pp.review_light()
    tb.pg.reset_pose(rig)
    down = next(o for o in bpy.data.objects if o.get("capucha") == "caida")
    up = next(o for o in bpy.data.objects if o.get("capucha") is True)
    down.hide_render, up.hide_render, up.hide_viewport = True, False, False
    h = abrigo_mago.adornos.HOOD
    nu = h["nu"]
    nv = len(up.data.vertices) // nu
    tb.fp.arms_down(rig, 1.0)                 # the game's pose; the hood only follows chest, neck and head
    bpy.context.view_layer.update()
    gone = tuck(hair_arm, up, nu, h["nv_mantle"]) if TUCK else set()
    C, R, caps = spheres(rig, hair_arm, style, hair_meshes, gone=gone)
    X0 = np.array([up.matrix_world @ v.co for v in up.data.vertices])
    head = np.array(rig.matrix_world @ rig.data.bones["Head"].head_local)
    before_poke = poke(hair_meshes, up, head)
    if os.environ.get("CAP_NOCOL"):
        C, R, caps = C[:0], R[:0], None
    X = solve(X0, hood_pins(nu, nv, h["nv_mantle"]), constraints(up.data, nu, up.get("costura_desde", -1)), C, R, caps)
    assert np.isfinite(X).all(), "the cloth solve blew up"
    X = unfold(X, X0, nu, nv, C, R)
    flipped = []                              # quads turned over by the solve (they show the lining)
    for j in range(nv - 1):
        for i in range(nu - 1):
            q = [j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i]
            n0 = np.cross(X0[q[2]] - X0[q[0]], X0[q[3]] - X0[q[1]])
            n1 = np.cross(X[q[2]] - X[q[0]], X[q[3]] - X[q[1]])
            if n0 @ n1 < 0:
                flipped.append((j, i))
    cen = X0.mean(0)
    for j in range(19, nv - 1):
        row = []
        for i in range(28, 36):
            q = [j * nu + i, j * nu + i + 1, (j + 1) * nu + i + 1, (j + 1) * nu + i]
            n0 = np.cross(X0[q[2]] - X0[q[0]], X0[q[3]] - X0[q[1]])
            c = X0[q].mean(0) - head
            row.append("%+.2f" % (n0 @ c / (np.linalg.norm(n0) * np.linalg.norm(c) + 1e-12)))
        print("REPOSO fila %d: %s" % (j, " ".join(row)))
    print("VUELTA %s: %d caras dadas vuelta %s" % (style, len(flipped), [f for f in flipped if f[0] >= 9]))
    inv = np.array(up.matrix_world.inverted())
    for v, p in zip(up.data.vertices, X):
        v.co = Vector((inv @ np.append(p, 1.0))[:3])
    up.data.update()
    inside = int((np.linalg.norm(X[:, None] - C[None], axis=2) < R[None] - 1e-3).any(axis=1).sum())
    after_poke = poke(hair_meshes, up, head)
    print("CLOTH %s: %d esferas; tela dentro de una esfera %d; pelo afuera de la capucha antes %d/%d, despues %d/%d; "
          "la tela se movio p50 %.1f p99 %.1f mm" % (style, len(C), inside, before_poke[0], before_poke[1],
                                                    after_poke[0], after_poke[1],
                                                    *np.percentile(np.linalg.norm(X - X0, axis=1), [50, 99]) * 1000))
    if os.environ.get("CAP_DEBUG"):        # trim red, the cloth's back face (the lining) blue
        for m in up.data.materials:
            nt = m.node_tree
            bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
            for l in list(bsdf.inputs["Base Color"].links):
                nt.links.remove(l)
            bsdf.inputs["Base Color"].default_value = (1, 0, 0, 1) if "ribete" in m.name else (0.5, 0.5, 0.5, 1)
            if "ribete" not in m.name:
                geo = nt.nodes.new("ShaderNodeNewGeometry")
                mix = nt.nodes.new("ShaderNodeMix"); mix.data_type = "RGBA"
                nt.links.new(geo.outputs["Backfacing"], mix.inputs["Factor"])
                mix.inputs[6].default_value = (0.5, 0.5, 0.5, 1); mix.inputs[7].default_value = (0, 0, 1, 1)
                nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])
        for o in hair_meshes:
            o.hide_render = True
    tiles = []
    head_z = head[2]
    scene = bpy.context.scene
    for k, rz in enumerate((0, -60, 180)):
        rig.rotation_mode = "XYZ"
        rig.rotation_euler = (0, 0, math.radians(rz))
        bpy.context.view_layer.update()
        cam = scene.camera
        cam.data.ortho_scale = 0.8
        cam.location = Vector((0, -20, head_z - 0.15))
        cam.rotation_euler = (math.radians(90), 0, 0)
        scene.render.resolution_x = scene.render.resolution_y = 420
        lbl = tb.pg.label_obj("%s %s" % (style, ("frente", "lado", "espalda")[k]))
        lbl.data.size = 0.035
        lbl.location = Vector((0, -5, head_z - 0.15 - 0.37))
        lbl.rotation_euler = (math.radians(90), 0, 0)
        p = os.path.join(tb.ap.OUT, "_tiles_capucha_cloth", "%s_%s_%d.png" % (style, tb.SEX, k))
        scene.render.filepath = p
        bpy.ops.render.render(write_still=True)
        bpy.data.objects.remove(lbl)
        tiles.append(p)
    rig.rotation_euler = (0, 0, 0)
    return tiles


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    male = "hombre" in args
    styles = [a for a in args if a != "hombre"] or ["media_melena", "lacio_largo", "alborotado"]
    os.makedirs(os.path.join(tb.ap.OUT, "_tiles_capucha_cloth"), exist_ok=True)
    rows = [run(s, male) for s in styles]
    tb.pg.stitch(rows, os.path.join(tb.pg.GAL, "capucha_cloth_%s.png" % ("m" if male else "f")))
