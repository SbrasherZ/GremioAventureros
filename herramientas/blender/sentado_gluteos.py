"""Seated-glutes corrective shape key ("Sit_Floor_Glutes") for any VRoid body and the cloth over it.

Sitting on the floor the buttocks flatten against it; the skinned body stays round (the author, 2026-11-23:
"in that seated form the glutes have to flatten a bit, and that also sends the thigh a little forward"). One
rule for every model: in the rest pose, the vertices behind the hip joints are pushed in along the sitting
direction (down and back) where they stand out furthest, with a smooth (C1) fall-off, and a little out to the
sides (the flesh goes somewhere). The field is a function of the rest position only, so the body and the soft
pieces over it (trousers, shirt) get the same key and stay together. Driven to 1 while seated on the floor; the
seat height measured on the posed meshes then drops by itself.

Rigid armour over the buttocks is not squashed (plates do not flatten).

Also here: `contact_key` ("Sit_Contact"), the pose corrective where a limb presses the soft trunk (thigh into belly
and breasts), and `belt_follows_thighs`.
"""
import numpy as np

KEY = "Sit_Floor_Glutes"
SQUASH = dict(
    depth=0.035,           # how far the furthest point goes in (m); 18 mm still read round (the author)
    reach=0.075,           # depth of the band that moves, from the furthest point inward (m): a wide flat seat
    dir=(0.0, 0.45, -0.89),  # sitting direction in the rest pose (down and back; the model faces -Y)
    behind=0.01,           # only behind the hip joints, ramped over `ramp` (keeps the crotch and belly out)
    ramp=0.03,
    top=0.02, bottom=-0.19,  # height window from the hip joint (m): the buttocks (-0.30 took the back of the thighs, which fold away)
    spread=0.35,           # sideways bulge, share of the push
)
SOFT = ("humano", "pantalon", "camisa")   # objects that squash (body, cloth); armour plates stay rigid


def field(co, hips, d0, p=SQUASH):
    """Displacement (n x 3) for rest positions co: pushed in along -dir by depth * (t / reach)^2, t = how far into
    the outer band; zero with zero slope at the band's inner edge, `depth` at the furthest point."""
    n = np.array(p["dir"]) / np.linalg.norm(p["dir"])
    s = co @ n
    t = np.clip(s - (d0 - p["reach"]), 0.0, None)
    push = p["depth"] * (t / p["reach"]) ** 2
    push *= seat_zone(co, hips, p)
    out = -push[:, None] * n[None, :]
    side = np.sign(co[:, 0]) * np.clip(np.abs(co[:, 0]) / 0.06, 0.0, 1.0)
    out[:, 0] += p["spread"] * push * side
    return out


def seat_zone(co, hips, p=SQUASH):
    """0..1 per rest point: behind the hip joints and at the height of the buttocks (smooth edges). Behind alone
    took in the heels (the furthest point down and back was a heel: the first key squashed the feet 36 mm)."""
    sm = lambda x: x * x * (3 - 2 * x)  # noqa: E731
    back = sm(np.clip((co[:, 1] - hips[1] - p["behind"]) / p["ramp"], 0.0, 1.0))
    dz = co[:, 2] - hips[2]
    high = sm(np.clip((p["top"] - dz) / p["ramp"], 0.0, 1.0)) * sm(np.clip((dz - p["bottom"]) / p["ramp"], 0.0, 1.0))
    return back * high


def add_key(objs, hips_head, floor_dir=None):
    """Adds (or rebuilds) KEY at value 0 on each soft object in objs; returns {name: largest move (m)}. hips_head:
    rest position of the Hips bone head (world). floor_dir: the floor's down direction seen from the pelvis at
    rest (Hips turn from rest, inverted, applied to -Z), for a pose with the pelvis rolled; default SQUASH dir. The
    band is measured on the body (the first object named humano)."""
    hips = np.array(hips_head)
    soft = [o for o in objs if o.type == "MESH" and any(k in o.name for k in SOFT)]
    body = next(o for o in soft if o.name.startswith("humano"))
    p = dict(SQUASH, dir=tuple(floor_dir)) if floor_dir is not None else SQUASH
    n = np.array(p["dir"]) / np.linalg.norm(p["dir"])
    bc = rest_co(body)
    zone = seat_zone(bc, hips, p) > 0.5
    d0 = float((bc[zone] @ n).max())
    out = {}
    for o in soft:
        if not o.data.shape_keys:
            o.shape_key_add(name="Basis", from_mix=False)
        kb = o.data.shape_keys.key_blocks.get(KEY) or o.shape_key_add(name=KEY, from_mix=False)
        co = rest_co(o)
        mv = field(co, hips, d0, p)
        M = np.array(o.matrix_world.to_3x3().inverted())
        base = np.array([v.co[:] for v in o.data.shape_keys.key_blocks["Basis"].data])
        new = base + mv @ M.T
        kb.data.foreach_set("co", new.ravel())
        kb.value = 0.0
        out[o.name] = float(np.linalg.norm(mv, axis=1).max())
    return out


def rest_co(o):
    """World rest positions (basis shape, no armature) of a mesh."""
    M = np.array(o.matrix_world)
    kb = o.data.shape_keys.key_blocks["Basis"] if o.data.shape_keys else None
    co = np.array([v.co[:] for v in (kb.data if kb else o.data.vertices)])
    return co @ M[:3, :3].T + M[:3, 3]


def set_value(objs, value):
    for o in objs:
        kb = o.data.shape_keys.key_blocks.get(KEY) if o.type == "MESH" and o.data.shape_keys else None
        if kb:
            kb.value = value


# ------------------------------------------------------------------ hip pieces over the hip crease

BELT = dict(share=0.35, radius=0.11, ahead=0.07, rigid=0.9)
# A piece skinned to Hips alone (a belt) does not move as the thigh folds up, and the skin of the hip crease swells
# over it: folded to the chest the belt's front went 22-28 mm into the thigh (the author: "the thigh has to touch
# the belt, not cross it"). One rule for every such piece: near the front of each hip joint (ahead of it, within
# radius) its vertices take up to `share` of that thigh's weight, faded smoothly, so the belt's front rides up
# with the thigh like a real belt. Pieces count when every vertex is >= rigid on Hips.
# Measured (female taiiku-zuwari, knees 104 deg): share 0 -> 24 mm, 0.35 -> 19.5, 0.6 -> 29, 0.8 -> 64 (past ~0.4 the
# belt's front turns with the thigh into the belly). Moving the skin under the belt onto Hips did nothing (22 mm).
# What is left is the buckle pressed between the folded thighs and the belly: the belt's shape (kit) decides it.


def belt_follows_thighs(objs, rig):
    """Re-weights the Hips-only pieces in objs; returns {name: vertices changed}."""
    M = rig.matrix_world
    H = {sd: np.array(M @ rig.data.bones[sd + "UpperLeg"].head_local) for sd in ("Left", "Right")}
    out = {}
    for o in objs:
        if o.type != "MESH" or not o.vertex_groups.get("Hips"):
            continue
        hips = o.vertex_groups["Hips"].index
        if any(max((g.weight for g in v.groups if g.group == hips), default=0.0) < BELT["rigid"] for v in o.data.vertices):
            continue
        co = rest_co(o)
        vg = {sd: o.vertex_groups.get(sd + "UpperLeg") or o.vertex_groups.new(name=sd + "UpperLeg") for sd in H}
        n = 0
        for i, p in enumerate(co):
            ws = {sd: belt_weight(p, H[sd]) for sd in H}
            tot = sum(ws.values())
            if tot < 1e-4:
                continue
            o.vertex_groups["Hips"].add([i], 1.0 - tot, "REPLACE")
            for sd, w in ws.items():
                if w > 1e-4:
                    vg[sd].add([i], w, "REPLACE")
            n += 1
        out[o.name] = n
    return out


def belt_weight(p, h, b=BELT):
    """Share of a thigh's weight for a rest point p of a hip piece; h: that thigh's hip joint (rest)."""
    a = h + np.array([0.0, -b["ahead"], 0.0])       # the model faces -Y: ahead of the joint
    u = max(0.0, 1.0 - np.linalg.norm(p - a) / b["radius"])
    front = min(1.0, max(0.0, (h[1] - p[1]) / 0.03))
    return b["share"] * u * u * (3 - 2 * u) * front


# ------------------------------------------------------------------ soft trunk squashed by whatever the pose presses on it

CONTACT_KEY = "Sit_Contact"
CONTACT = dict(
    margin=0.002,          # left between the squashed flesh and what presses it (m)
    reach=0.035,           # fall-off around the dent, rest distance (m): a soft edge, not a cut
    guard=0.08,            # a limb face this near the vertex at rest is its own crease, not a press (m; 0.06 took
                           # the hip crease and the armpit)
    max_depth=0.07,        # deeper than this is the far side of the limb, not a press (m)
    facing=-0.3,           # trunk and limb skin normals must face each other at least this much (dot)
    spread=0.25,           # flesh pushed out around the dent, share of the dent (it goes somewhere)
    rounds=6, iters=60,    # female taiiku-zuwari: 63 mm -> 0 in 3 rounds
)
LIMB = ("UpperLeg", "LowerLeg", "Foot", "Toes", "UpperArm", "LowerArm", "Hand", "Proximal", "Intermediate", "Distal")
TRUNK = ("Hips", "Spine", "Chest", "UpperChest", "Bust")
# The author (2026-11-23): belly and breasts, big ones above all, "have to collide and flatten as they really do
# against whatever it is, her legs or whatever the pose brings". One rule for every body and pose: the trunk's skin
# (vertices whose strongest bone is a trunk or bust bone) that a limb's skin goes through is pushed out to that
# limb's surface, the dent is spread harmonically over `reach` and a little flesh bulges around it. It is a pose
# corrective, computed on the posed meshes: one key per pose (and body shape), driven to 1 with that pose.


def is_limb(name):
    return any(k in name for k in LIMB)


def is_trunk(name):
    return any(name == k or k in name for k in TRUNK) and not is_limb(name)


def dominant(o, bones=None):
    """Strongest group per vertex, among `bones` (deform bone names) when given: other groups are not weights."""
    gi = {g.index: g.name for g in o.vertex_groups if bones is None or g.name in bones}
    out = []
    for v in o.data.vertices:
        gs = [g for g in v.groups if g.group in gi]
        out.append(gi[max(gs, key=lambda g: g.weight).group] if gs else "")
    return out


def posed(o, normals=False):
    """World positions (and vertex normals) of the evaluated mesh: armature and shape keys applied."""
    import bpy
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    a = np.empty(len(me.vertices) * 3)
    me.vertices.foreach_get("co", a)
    nrm = None
    if normals:
        nrm = np.empty(len(me.vertices) * 3)
        me.vertex_normals.foreach_get("vector", nrm)
    ev.to_mesh_clear()
    M = np.array(o.matrix_world)
    co = a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]
    if not normals:
        return co
    n = nrm.reshape(-1, 3) @ M[:3, :3].T
    return co, n / np.maximum(np.linalg.norm(n, axis=1), 1e-9)[:, None]


def skin_mats(o, rig):
    """Per vertex the world-space 3x3 the armature applies to a shape-key offset (linear blend, normalised)."""
    Mr = np.array(rig.matrix_world.to_3x3())
    Mi = np.linalg.inv(Mr)
    bm = {pb.name: Mr @ np.array((pb.matrix @ pb.bone.matrix_local.inverted()).to_3x3()) @ Mi
          for pb in rig.pose.bones if pb.bone.use_deform}
    gi = {g.index: g.name for g in o.vertex_groups}
    A = np.tile(np.eye(3), (len(o.data.vertices), 1, 1))
    for v in o.data.vertices:
        acc, tot = np.zeros((3, 3)), 0.0
        for g in v.groups:
            m = bm.get(gi[g.group])
            if m is not None and g.weight > 0:
                acc += g.weight * m
                tot += g.weight
        if tot > 0:
            A[v.index] = acc / tot
    return A


def add_offsets(o, rig, kb, delta_world):
    """Adds a posed world displacement to the shape key kb (value 1), as the rest offset that gives it."""
    A = skin_mats(o, rig)
    Mo = np.linalg.inv(np.array(o.matrix_world.to_3x3()))
    d = np.einsum("nij,nj->ni", np.linalg.inv(A), delta_world) @ Mo.T
    cur = np.empty(len(kb.data) * 3)
    kb.data.foreach_get("co", cur)
    kb.data.foreach_set("co", (cur.reshape(-1, 3) + d).ravel())


def inside(tree, p):
    """p inside a closed mesh: odd crossings straight up and along +X (normals not trusted)."""
    from mathutils import Vector
    for d in (Vector((0, 0, 1)), Vector((1, 0, 0))):
        n, o = 0, p.copy()
        for _ in range(24):
            hit = tree.ray_cast(o, d, 3.0)[0]
            if hit is None:
                break
            n += 1
            o = hit + d * 1e-5
        if n % 2 == 0:
            return False
    return True


def contact_key(objs, rig, name=CONTACT_KEY, p=CONTACT, log=print):
    """Builds (or rebuilds) `name` on the body and its soft cloth for the current pose, value 1. Returns the
    deepest press left (m) after the rounds."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    from mathutils.kdtree import KDTree
    soft_objs = [o for o in objs if o.type == "MESH" and any(k in o.name for k in SOFT)]
    body = next(o for o in soft_objs if o.name.startswith("humano"))
    cloth = [o for o in soft_objs if o is not body]
    keys = {}
    for o in soft_objs:
        if not o.data.shape_keys:
            o.shape_key_add(name="Basis", from_mix=False)
        kb = o.data.shape_keys.key_blocks.get(name) or o.shape_key_add(name=name, from_mix=False)
        base = np.empty(len(kb.data) * 3)
        o.data.shape_keys.key_blocks["Basis"].data.foreach_get("co", base)
        kb.data.foreach_set("co", base)
        kb.value = 1.0
        keys[o] = kb
    dom = dominant(body, {b.name for b in rig.data.bones if b.use_deform})
    soft = np.array([is_trunk(d) for d in dom])
    rest = rest_co(body)
    polys = [pl.vertices[:] for pl in body.data.polygons]
    limb_polys = [pl for pl in polys if is_limb(dom[pl[0]])]
    nbr_mean = edge_mean(body)
    deep = 0.0
    for rnd in range(p["rounds"]):
        P, N = posed(body, normals=True)
        verts = [Vector(x) for x in P]
        tree = BVHTree.FromPolygons(verts, limb_polys)
        whole = BVHTree.FromPolygons(verts, polys)
        need = np.zeros_like(P)
        pinned = np.zeros(len(P), bool)
        for i in np.nonzero(soft)[0]:
            loc, nor, fi, dist = tree.find_nearest(verts[i], p["max_depth"])
            if loc is None or (verts[i] - loc).dot(nor) >= 0:
                continue
            # a press has the two skins facing each other; skin that runs on from the trunk into the limb (side of
            # the hip, under the buttock: +0.3..+0.84) is the skinning's own fold, and pushing it crumpled the seat
            if Vector(N[i]).dot(nor) > p["facing"]:
                continue
            # inside the closed body just off its own skin (behind a thin finger face alone read 64 mm)
            if not inside(whole, verts[i] + Vector(N[i]) * 0.001):
                continue
            if np.linalg.norm(rest[list(limb_polys[fi])] - rest[i], axis=1).min() < p["guard"]:
                continue
            need[i] = np.array(loc - Vector(P[i])) + np.array(nor) * p["margin"]
            pinned[i] = True
        deep = float(np.linalg.norm(need, axis=1).max()) if pinned.any() else 0.0
        log("contact round %d: %d trunk vertices pressed, deepest %.1f mm" % (rnd, int(pinned.sum()), deep * 1000))
        if not pinned.any() or deep < 0.001:
            break
        D = harmonic(need, pinned, soft, rest, nbr_mean, p)
        m = np.linalg.norm(D, axis=1)[:, None]
        M = m.copy()
        for _ in range(8):
            M[soft] = nbr_mean(M)[soft]
        D += p["spread"] * np.clip(M - m, 0.0, None) * N * soft[:, None]
        move_with_cloth(body, cloth, rig, keys, P, D)
    for o in cloth:
        cloth_outside(body, o, rig, keys[o], p, log)
    return deep


def move_with_cloth(body, cloth, rig, keys, P, D):
    """Adds the posed move D of the body's skin (at posed positions P) to its key, and to each soft cloth over it."""
    from mathutils import Vector
    from mathutils.kdtree import KDTree
    kdb = KDTree(len(P))
    for i, x in enumerate(P):
        kdb.insert(Vector(x), i)
    kdb.balance()
    add_offsets(body, rig, keys[body], D)
    for o in cloth:                           # soft cloth over the trunk takes the move of the skin under it
        C = posed(o)
        Dc = np.zeros_like(C)
        for i, x in enumerate(C):
            wsum = 0.0
            for _, j, dd in kdb.find_n(Vector(x), 3):
                if dd < 0.03:
                    wt = 1.0 / (dd + 1e-3)
                    Dc[i] += wt * D[j]
                    wsum += wt
            if wsum:
                Dc[i] /= wsum
        add_offsets(o, rig, keys[o], Dc)


def edge_mean(o):
    e = np.array([ed.vertices[:] for ed in o.data.edges])
    deg = np.maximum(np.bincount(e.ravel(), minlength=len(o.data.vertices)), 1)[:, None]

    def mean(X):
        S = np.zeros_like(X)
        np.add.at(S, e[:, 0], X[e[:, 1]])
        np.add.at(S, e[:, 1], X[e[:, 0]])
        return S / deg
    return mean


def harmonic(need, pinned, movable, rest, nbr_mean, p):
    """Displacement field: pinned vertices hold `need`, movable ones within `reach` (rest distance) of a pinned one
    are filled harmonically, the rest hold 0 (a soft edge, not a cut)."""
    from mathutils import Vector
    from mathutils.kdtree import KDTree
    kd = KDTree(int(pinned.sum()))
    for j, i in enumerate(np.nonzero(pinned)[0]):
        kd.insert(Vector(rest[i]), j)
    kd.balance()
    near = np.array([kd.find(Vector(x))[2] if s else 1e9 for x, s in zip(rest, movable)])
    free = movable & ~pinned & (near < p["reach"])
    D = need.copy()
    for _ in range(p["iters"]):
        D[free] = nbr_mean(D)[free]
    return D


CLOTH = dict(margin=0.0015, cover=0.04, rounds=3)
# The author (2026-11-25), female taiiku-zuwari: under the folded thighs the trousers' crotch crumpled and skin showed
# through it (pink patch), with or without the seated keys: the kit's cloth weights do not follow the skin at deep
# hip flexion. One rule for any soft cloth and pose: a cloth vertex less than `margin` over the skin under it (within
# `cover`) goes out along that skin's normal to `margin`, with the same soft edge as the presses.


def cloth_outside(body, o, rig, kb, p=CONTACT, log=print, c=CLOTH):
    """Adds to kb (o's contact key) what keeps o's vertices outside body's skin; returns the deepest left (m)."""
    from mathutils import Vector
    from mathutils.bvhtree import BVHTree
    rest = rest_co(o)
    mean = edge_mean(o)
    allv = np.ones(len(rest), bool)
    polys = [pl.vertices[:] for pl in body.data.polygons]
    deep = 0.0
    for rnd in range(c["rounds"]):
        tree = BVHTree.FromPolygons([Vector(x) for x in posed(body)], polys)
        C = posed(o)
        need = np.zeros_like(C)
        pinned = np.zeros(len(C), bool)
        for i, x in enumerate(C):
            loc, nor, _, _ = tree.find_nearest(Vector(x), c["cover"])
            if loc is None:
                continue
            s = (Vector(x) - loc).dot(nor)
            if s < c["margin"]:
                need[i] = np.array(nor) * (c["margin"] - s)
                pinned[i] = True
        deep = float(np.linalg.norm(need, axis=1).max()) if pinned.any() else 0.0
        log("%s outside the skin, round %d: %d vertices in, deepest %.1f mm" % (o.name, rnd, int(pinned.sum()),
                                                                                 deep * 1000))
        if deep < 0.0005:
            break
        add_offsets(o, rig, kb, harmonic(need, pinned, allv, rest, mean, p))
    return deep


if __name__ == "__main__":
    assert is_trunk("UpperChest") and is_trunk("J_Sec_L_Bust1") and not is_trunk("LeftUpperLeg")
    assert is_limb("LeftIndexProximal") and not is_limb("Spine")
    h = np.array([0.08, 0.0, 0.9])
    assert abs(belt_weight(h + np.array([0, -BELT["ahead"], 0]), h) - BELT["share"]) < 1e-9
    assert belt_weight(h + np.array([0, 0.05, 0]), h) == 0.0          # behind the joint: untouched
    # self-check of the field: furthest point moves `depth` in, inner band edge and the front do not move
    hips = np.array([0.0, 0.0, 1.0])
    n = np.array(SQUASH["dir"]) / np.linalg.norm(SQUASH["dir"])
    far = hips + np.array([0.05, 0.2, -0.12])
    d0 = float(far @ n)
    pts = np.array([far, far - n * SQUASH["reach"], hips + np.array([0.0, -0.1, -0.1])])
    d = field(pts, hips, d0)
    assert abs(-(d[0] @ n) - SQUASH["depth"]) < 1e-9, d[0]
    assert np.allclose(d[1], 0) and np.allclose(d[2], 0), d
    print("ok")
