"""Measures the saved hall: heights, supports, floating parts, clashes, which way every seat looks, and free paths for a 1.8 m person.
blender -b salida/gremio_nuevo.blend --python medir.py      (writes salida/medicion.txt; exit code 1 when something fails)
"""
import sys, os, math; sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import bpy, numpy as np
from mathutils import Vector
from mathutils.bvhtree import BVHTree
import distribucion as D

CORNER = "--rincon" in sys.argv  # the two-style corner: no whole-hall paths
LOG, BAD = [], []
def say(ok, *t): line = ("ok    " if ok else "FALLA ") + " ".join(map(str, t)); LOG.append(line); (None if ok else BAD.append(line))
MM = lambda v: f"{v * 1000:.1f} mm"
obs = [o for o in bpy.data.objects if o.type == "MESH" and "piezas" in o]; G, T, B = {}, {}, {}
where = {o: o.users_collection[0].name for o in obs}
for o in obs:
    me = o.data; v = np.empty(len(me.vertices) * 3); me.vertices.foreach_get("co", v); v = v.reshape(-1, 3); m = np.array(o.matrix_world)
    G[o] = v @ m[:3, :3].T + m[:3, 3]; me.calc_loop_triangles(); t = np.empty(len(me.loop_triangles) * 3, int); me.loop_triangles.foreach_get("vertices", t); T[o] = t.reshape(-1, 3); B[o] = (G[o].min(0), G[o].max(0))
TREE = {}
def tree(o):
    if o not in TREE: TREE[o] = BVHTree.FromPolygons(G[o].tolist(), T[o].tolist())
    return TREE[o]
def parts(o): return [(a, int(b), int(c)) for a, b, c in (q.split("|") for q in o["piezas"])]

# 1. every solid of every piece touches another one of its piece (nothing floats), within 2.5 mm
for key in sorted({o["pieza"] for o in obs}):
    if key.startswith(("Piso", "Tablazon", "Muro", "Hastial")): continue  # laid on their beds; walls are checked by eye
    o = next(x for x in obs if x["pieza"] == key); P = parts(o); n = len(P); dad = list(range(n)); g = G[o]
    def root(i):
        while dad[i] != i: dad[i] = dad[dad[i]]; i = dad[i]
        return i
    lo = np.array([g[b:c].min(0) for _, b, c in P]); hi = np.array([g[b:c].max(0) for _, b, c in P]); tr = T[o]; first = tr.min(1); order = np.argsort(first); tr = tr[order]; first = first[order]; sub = {}
    def st(i):
        if i not in sub:
            _, b, c = P[i]; a, z = np.searchsorted(first, [b, c]); sub[i] = BVHTree.FromPolygons(g[b:c].tolist(), (tr[a:z] - b).tolist())
        return sub[i]
    for i in range(n):
        for j in np.where(((lo[i] - .0025 <= hi) & (lo <= hi[i] + .0025)).all(1))[0]:
            if j <= i or root(i) == root(j): continue
            hit = bool(st(i).overlap(st(j)))
            if not hit:
                for a, b in ((i, j), (j, i)):
                    q = g[P[a][1]:P[a][2]]; q = q[((q >= lo[b] - .0025) & (q <= hi[b] + .0025)).all(1)]
                    if len(q) and any((r := st(b).find_nearest(Vector(x), .0026))[0] is not None for x in q[:: max(1, len(q) // 60)]): hit = True; break
                    if (lo[a] >= lo[b]).all() and (hi[a] <= hi[b]).all(): hit = True; break
            if hit: dad[root(i)] = root(j)
    groups = {}
    for i in range(n): groups.setdefault(root(i), []).append(i)
    base = min(lo[:, 2]); main = max(groups.values(), key=len); loose = []
    ware = key.startswith("Vajilla")
    for q in groups.values():
        low = min(lo[i][2] for i in q)
        if q is main and not ware: continue
        if ware: rest = .50 if "Mesita" in key else .75; (abs(low - rest) > .0025) and loose.append((P[q[0]][0], MM(low - rest)))
        elif abs(low - base) > .002 or base > .01: loose.append((P[q[0]][0], len(q), [round(float(x), 3) for x in (lo[q[0]] + hi[q[0]]) / 2 - np.array(o.location)]))
    if loose and where[o] != "Muebles" or key in ("Chimenea",):  # a joint that lands in the neighbouring piece (a tie in its post)
        near = [x for x in obs if x is not o and (B[x][0] < B[o][1]).all() and (B[o][0] < B[x][1]).all() and not x["pieza"].startswith(("Piso", "Tablazon"))]
        keep = []
        for q in groups.values():
            if q is main: continue
            low = min(lo[i][2] for i in q)
            if abs(low - base) > .002 and not any(st(i).overlap(tree(x)) for i in q for x in near): keep.append((P[q[0]][0], len(q), [round(float(x), 3) for x in (lo[q[0]] + hi[q[0]]) / 2]))
        loose = keep
    say(not loose, key, f"{n} partes unidas" if not loose else f"partes sueltas: {loose[:8]}")

# 2. standing pieces stand on the floor; the rest on what carries them
HANG = {"TablonMisiones", "MapaRegion", "FarolPared", "Estandarte", "EstandarteAlto", "Astrolabio"} | {x["pieza"] for x in obs if x["pieza"].startswith("Emblema")}; DAIS = next((x for x in obs if x["pieza"] == "Tarima"), None)
for o in obs:
    k, low = o["pieza"], B[o][0][2]
    if where[o] != "Muebles" or k in HANG or k.startswith(("Lampara", "Vajilla")): continue
    if k == "Caja" and low > .1: under = max(B[x][1][2] for x in obs if x["pieza"] == "Caja" and B[x][1][2] < low + .1 and abs(x.location.x - o.location.x) < .2); say(abs(low - under) < .002, "caja apilada, luz con la de abajo", MM(low - under)); continue
    if k == "CartelMostrador": m = next(x for x in obs if x["pieza"] == "Mostrador"); h = tree(m).ray_cast(Vector((o.location.x + D.COUNTER_L / 2 - .08 - D.BAY * D.SHOP_BAYS, o.location.y, low + .3)), Vector((0, 0, -1)))[0]; say(h is not None and abs(low - h.z) < .006, "cartel parado sobre la tapa del mostrador, luz", MM(low - h.z) if h else "sin tapa debajo"); continue
    if low > .01 and DAIS: h = tree(DAIS).ray_cast(Vector(((B[o][0][0] + B[o][1][0]) / 2 + .07, .07 + (B[o][0][1] + B[o][1][1]) / 2, low + .3)), Vector((0, 0, -1)))[0]; say(h is not None and abs(low - h.z) < .0025, k, "sobre la tarima, luz", MM(low - h.z) if h else "sin tarima debajo"); continue
    if abs(low) > .001: say(False, k, "no apoya en el piso:", MM(low))
say(True, "apoyo en el piso revisado en", sum(where[o] == "Muebles" for o in obs), "muebles")

# 3. hung pieces touch what holds them
for o in obs:
    if o["pieza"] in HANG or o["pieza"].startswith("Lampara"):
        near = 9
        for x in obs:
            if where[x] in ("Edificio", "Techo") and (B[x][0] - .06 <= B[o][1]).all() and (B[o][0] - .06 <= B[x][1]).all():
                if tree(o).overlap(tree(x)): near = 0; break
                for a, b in ((o, x), (x, o)):
                    q = G[a]; q = q[((q >= B[b][0] - .06) & (q <= B[b][1] + .06)).all(1)]
                    for p in q[:: max(1, len(q) // 400)]:
                        r = tree(b).find_nearest(Vector(p), .06)
                        if r[0] is not None: near = min(near, r[3])
        say(near < .006, o["pieza"], [round(q, 2) for q in o.location], "a", MM(near), "de su apoyo")

# 4. clashes between pieces: furniture against everything, how deep
def depth(a, b):
    """Deepest vertex of a inside b, by rays (odd crossings)."""
    q = G[a]; q = q[((q >= B[b][0]) & (q <= B[b][1])).all(1)]; t = tree(b); best = 0
    for p in q[:: max(1, len(q) // 1500)]:
        p = Vector(p); n = 0; s = p.copy(); d = Vector((.577, .211, .789)).normalized()
        while n < 60:
            h = t.ray_cast(s, d)
            if h[0] is None: break
            n += 1; s = h[0] + d * 1e-5
        if n % 2: best = max(best, t.find_nearest(p)[3])
    return best
seen = 0
for i, o in enumerate(obs):
    if where[o] != "Muebles": continue
    for x in obs:
        if x is o or (where[x] == "Muebles" and obs.index(x) < i): continue
        if not ((B[x][0] < B[o][1]).all() and (B[o][0] < B[x][1]).all()): continue
        if x["pieza"].startswith("Piso") or (o["pieza"] in HANG and where[x] != "Muebles") or o["pieza"].startswith("Lampara"): continue
        if tree(o).overlap(tree(x)):
            seen += 1; dd = max(depth(o, x), depth(x, o)); say(dd < .0025, "contacto", o["pieza"], "-", x["pieza"], [round(q, 2) for q in o.location], "hondura", MM(dd))
say(True, "pares que se tocan:", seen)

# 5. seats look at their table; the back is on the far side
def seat(o, target, name):
    v = G[o] - np.array(o.location); f = np.array(D.facing(math.degrees(o.rotation_euler.z))); to = np.array(target) - np.array(o.location)[:2]; ang = math.degrees(math.acos(np.clip(f @ to / np.linalg.norm(to), -1, 1)))
    back = v[v[:, 2] > .72][:, :2].mean(0) @ (to / np.linalg.norm(to)); say(ang < 50 and back < -.02, o["pieza"], [round(q, 2) for q in o.location][:2], f"mira a {name} ({ang:.0f}°), respaldo {-back * 100:.0f} cm del lado de afuera")
for o in obs:
    if o["pieza"] == "Silla": seat(o, min(tuple(x.location[:2] for x in obs if x["pieza"] == "EscritorioJefe") or ((-.75, .75),) if CORNER else (D.T_A, D.T_B), key=lambda t: math.dist(t, o.location[:2])), "su mesa")
    if o["pieza"] == "SillonHogar": seat(o, (D.IX0, D.HEARTH_Y), "la chimenea")

# 6. heights
def top(o, lab): return max(G[o][b:c][:, 2].max() for a, b, c in parts(o) if a == lab)
one = {o["pieza"]: o for o in obs}
for k, lab, want in (("Silla", "asiento", .45), ("Banco", "asiento", .45), ("Mesa", "tabla", .75), ("MesaLarga", "tabla", .75), ("Mostrador", "tapa", 1.05)):
    if k not in one: continue
    h = top(one[k], lab); say(abs(h - want) < .008, k, f"alto {h:.3f} m (pedido {want})")
for k in ("Mesa", "MesaLarga"):
    if k not in one: continue
    g = G[one[k]]; P = [(a, b, c) for a, b, c in parts(one[k]) if a == "tabla"]; z = min(g[b:c][:, 2].min() for _, b, c in P); say(z > .66, k, f"rodillas: {z:.3f} m libres bajo la tabla")

if D.MODO != "vacio" and not CORNER:  # queues against pillars: the author saw one cross a pillar on 2026-12-27
    for i, l in enumerate(D.lanes()):
        for k in range(4):
            q = (D.COUNTER[0] + l, D.COUNTER[1] - D.QUEUE_FIRST - k * D.QUEUE_STEP); gap = min(max(abs(q[0] - a), abs(q[1] - b)) for a in D.TRUSS_X for b in D.POST_Y) - D.BODY - D.PILLAR; say(gap > .15, "fila", i + 1, "lugar", k + 1, "a", MM(gap), "del pilar más cercano")

# closed solids face outwards: Unity does not draw a face seen from behind (every sweep was inside out until 2026-12-27)
import bmesh
from collections import Counter
inward, seen_mesh = Counter(), set()
for o in obs:
    if o.data in seen_mesh: continue
    seen_mesh.add(o.data); b = bmesh.new(); b.from_mesh(o.data); done = set()
    for f0 in b.faces:
        if f0 in done: continue
        stack, vol, closed = [f0], 0, True; done.add(f0); c0 = f0.verts[0].co.copy()
        while stack:
            f = stack.pop(); p = [v.co - c0 for v in f.verts]; vol += sum(p[0].dot(p[i].cross(p[i + 1])) for i in range(1, len(p) - 1))
            for e in f.edges:
                closed &= len(e.link_faces) == 2
                for g in e.link_faces:
                    if g not in done: done.add(g); stack.append(g)
        if closed and vol < 0: inward[(o.name, o.data.materials[f0.material_index].name)] += 1
    b.free()
say(not inward, "caras hacia adentro:", dict(inward.most_common(12)) if inward else "ninguna")

# 7. a 1.8 m person of 0.6 m wide walks from the door to every place
S = .05; nx, ny = round((D.IX1 - D.IX0) / S), round((D.IY1 - D.IY0) / S); occ = np.zeros((nx, ny), bool)
for o in obs:
    if o["pieza"].startswith(("Piso", "AlfombraNave", "Tablazon", "Cabio")): continue
    a, b, c = (G[o][T[o][:, i]] for i in range(3)); z = np.minimum(np.minimum(a[:, 2], b[:, 2]), c[:, 2]); hi = np.maximum(np.maximum(a[:, 2], b[:, 2]), c[:, 2]); k = (z < D.FIGURE + .05) & (hi > .03); a, b, c = a[k], b[k], c[k]
    for u in np.linspace(0, 1, 9):
        for w in np.linspace(0, 1 - u, max(2, round(9 * (1 - u)))):
            p = a + (b - a) * u + (c - a) * w; p = p[(p[:, 2] < D.FIGURE + .05) & (p[:, 2] > .03)]; i, j = ((p[:, 0] - D.IX0) / S).astype(int), ((p[:, 1] - D.IY0) / S).astype(int); q = (i >= 0) & (i < nx) & (j >= 0) & (j < ny) & (p[:, 0] >= D.IX0) & (p[:, 1] >= D.IY0); occ[i[q], j[q]] = True
def grown(r):
    m = round(r / S); out = occ.copy(); out[:m] = out[-m:] = True; out[:, :m] = out[:, -m:] = True
    for di in range(-m, m + 1):
        for dj in range(-m, m + 1):
            if di * di + dj * dj <= m * m: out |= np.roll(np.roll(occ, di, 0), dj, 1)
    return out
def flood(block, x, y):
    i, j = int((x - D.IX0) / S), int((y - D.IY0) / S); seen = np.zeros_like(block); st = [(i, j)]
    while st:
        a, b = st.pop()
        if 0 <= a < nx and 0 <= b < ny and not seen[a, b] and not block[a, b]: seen[a, b] = True; st += [(a+1, b), (a-1, b), (a, b+1), (a, b-1)]
    return seen
goals = {"mostrador": (.7, 10.75), "atrás del mostrador": (-1, 12.6), "puerta del depósito": (-.5, 13.1), "tablón": (7.9, D.BOARD_Y), "chimenea": (-6.9, 9.0), "puerta de la sala de clase": (8.2, 9.5), "puerta del Jefe": (8.2, .5), "buzón": (2.0, -2.8), "armero": (-4.5, -2.8), "mapa": (8.2, 11.6)}
walk = {r: flood(grown(r / 2), -.5, -2.6) for r in (.6, .9, 1.2)}
for n, (x, y) in ({} if CORNER else goals).items():
    i, j = int((x - D.IX0) / S), int((y - D.IY0) / S); w = [r for r, s in walk.items() if s[max(0, i-3):i+4, max(0, j-3):j+4].any()]; say(bool(w), f"se llega a {n} con paso de", f"{max(w)} m o más" if w else "menos de 0.6 m")
print("\n".join(LOG)); print("FALLAS", len(BAD)); open(os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "medicion.txt"), "w", encoding="utf8").write("\n".join(LOG) + f"\nFALLAS {len(BAD)}\n"); sys.stdout.flush(); os._exit(1 if BAD else 0)
