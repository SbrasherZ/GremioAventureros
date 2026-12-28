"""What shows through civil clothes: skin that should be covered, and one layer through another, seen from outside with the
backs of faces culled as in Unity. Counts sample points visible from any of 26 directions, per pose, bust bar and creator keys.

    blender --background --factory-startup --python ropa_civil_medir.py -- sx=f piezas=uniforme_arriba_f,uniforme_falda_f [de=folder] [bajo=0.10] [capas=1]

bajo: lowest skin height that must stay covered (x ZK; default LOW). capas=1: also the points of every piece that another one
hides at rest (trousers in the boots, glove under the cuff) and that come into sight.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import ropa_civil_hojas as rh  # noqa: E402
import tela_base as tb  # noqa: E402

DIRS = np.array([(x, y, z) for x in (-1, 0, 1) for y in (-1, 0, 1) for z in (-1, 0, 1) if (x, y, z) != (0, 0, 0) and not (z < 0 and x == y == 0)], float)
DIRS /= np.linalg.norm(DIRS, axis=1)[:, None]


def posed(o):
    dg = bpy.context.evaluated_depsgraph_get()
    me = o.evaluated_get(dg).to_mesh()
    me.calc_loop_triangles()
    V = np.array([v.co for v in me.vertices])
    T = np.array([t.vertices[:] for t in me.loop_triangles])
    M = np.array([t.material_index for t in me.loop_triangles])
    o.evaluated_get(dg).to_mesh_clear()
    return V, T, M


def scene(objs):
    Vs, Ts, off = [], [], 0
    for o in objs:
        V, T, _ = posed(o)
        Vs.append(V)
        Ts.append(T + off)
        off += len(V)
    V, T = np.vstack(Vs), np.vstack(Ts)
    N = np.cross(V[T[:, 1]] - V[T[:, 0]], V[T[:, 2]] - V[T[:, 0]])
    N /= np.maximum(np.linalg.norm(N, axis=1), 1e-12)[:, None]
    return V, T, N, BVHTree.FromPolygons(V.tolist(), T.tolist())


def seen(q, n, N, bvh, eps=2e-4):
    """Whether the point q (normal n) can be seen from outside: a ray leaving it meets no front face from behind."""
    for d in DIRS:
        if d @ n < 0.35:
            continue
        p, dv = Vector(q + n * eps), Vector(d)
        while True:
            loc, _, k, _ = bvh.ray_cast(p, dv, 1.2)
            if loc is None:
                return True
            if N[k] @ d > 0:        # its front looks outside: it hides the point
                break
            p = loc + dv * 1e-5
    return False


LOW = 0.97      # x ZK, m: under it the skin shows from below the skirt, as it should
INSIDE = 0.012  # m from anything in sight: nearer than that a change of pose may well show it


def deep(P, N0, ix, N, bvh):
    ok = {i: seen(P[i], N0[i], N, bvh) for i in ix}
    vis = np.array([P[i] for i in ix if ok[i]]).reshape(-1, 3)
    return np.array([i for i in ix if not ok[i] and (not len(vis) or np.linalg.norm(vis - P[i], axis=1).min() > INSIDE)], int)


def samples(body, objs, top, low=LOW, layers=False):
    """Skin points and shirt points that nothing shows of at rest (T, bust 35): what must stay hidden."""
    V, T, N, bvh = scene([body] + objs)
    nb = len(posed(body)[0])
    TB = posed(body)[1]
    vn = tb.vnormals(V[:nb], TB)
    z = V[:nb, 2]
    A = 0.24 * (1.13 if tb.SEX == "m" else 1)
    out = [(body, deep(V, vn, [i for i in range(nb) if low * tb.ZK < z[i] < 1.40 * tb.ZK and abs(V[i, 0]) < A], N, bvh))]
    if top is not None:
        P, TT, M = posed(top)
        names = [m.name for m in top.data.materials]
        white = np.unique(TT[M == names.index("uniforme_camisa")]) if "uniforme_camisa" in names else np.array([], int)
        nn = tb.vnormals(P, TT)
        out.append((top, deep(P, nn, white, N, bvh)))
    if layers:
        for o in objs:
            P, TT, _ = posed(o)
            # nearer than INSIDE to a hem is still hidden cloth: only what lies well under another piece counts
            out.append((o, deep(P, tb.vnormals(P, TT), np.arange(0, len(P), 2), N, bvh)))
    return out


CASES = [(p, b, {}) for p in ("T", "abajo", "paso", "guardia", "adelante") for b in (0, 35, 55, 75, 100)] + \
        [(p, 35, k) for p in ("T", "abajo", "adelante") for k in
         ({"Weight_Heavy": 1.0}, {"Weight_Thin": 1.0}, rh.MIX, {"Weight_Heavy": 1.0, "Hips_Wide": 1.0, "Shoulders_Wide": 1.0},
          {"Muscle_High": 1.0, "Arms_Thick": 1.0, "Waist_Narrow": 1.0})] + [("sentada", 55, {})]


def main():
    a = dict(x.split("=", 1) for x in sys.argv[sys.argv.index("--") + 1:] if "=" in x)
    sx = a.get("sx", "f")
    body, rig, obs = rh.dress(sx, a["piezas"].split(","), a.get("de", ap.OUT))
    top = next((o for o in obs if "arriba" in o.name), None)
    rh.pose(rig, "T")
    rh.set_shape([body] + obs, 35 if sx == "f" else 0, {})
    layers = "capas" in a
    pts = samples(body, obs, None if layers else top, float(a.get("bajo", LOW)), layers)
    print("MEDIDA muestras: piel %d%s" % (len(pts[0][1]), ", camisa bajo el chaleco %d" % len(pts[1][1]) if top and not layers else ""))
    tot = np.zeros(len(pts) if layers else 2, int)
    for ps, bar, keys in CASES:
        if sx == "m" and bar not in (0, 35):
            continue
        if sx == "m" and not keys and bar:
            continue
        rh.pose(rig, ps)
        fl.drive_sit_keys(rig, obs)
        rh.set_shape([body] + obs, bar, keys)
        if ps == "sentada":
            fl.drive_sit_keys(rig, [o for o in obs if o.data.shape_keys and "Sit_L" in o.data.shape_keys.key_blocks])
        V, T, N, bvh = scene([body] + obs)
        res = []
        for o, ix in pts:
            P, TT, _ = posed(o)
            nn = tb.vnormals(P, TT)
            bad = [i for i in ix if seen(P[i], nn[i], N, bvh)]
            res.append(len(bad))
            if bad and a.get("donde"):
                R = np.array([o.data.shape_keys.key_blocks[0].data[i].co for i in bad])
                print("     %s: media x %.2f y %.2f z %.2f, z %.2f..%.2f" % (o.name, np.abs(R[:, 0]).mean(), R[:, 1].mean(), R[:, 2].mean(), R[:, 2].min(), R[:, 2].max()))
        tot[:len(res)] += res
        print("MEDIDA %-9s busto %3d %-44s piel a la vista %3d%s" % (ps, bar, " ".join(keys), res[0],
              "".join(", %s %d" % (o.name, n) for (o, _), n in zip(pts[1:], res[1:])) if layers else
              ", camisa que atraviesa %3d" % res[1] if len(res) > 1 else ""))
    print("MEDIDA TOTAL piel %d, " % tot[0] + (", ".join("%s %d de %d" % (o.name, n, len(ix)) for (o, ix), n in zip(pts[1:], tot[1:])) if layers else "camisa %d" % tot[1]))


if __name__ == "__main__":
    main()
