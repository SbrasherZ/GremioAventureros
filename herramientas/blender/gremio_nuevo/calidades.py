"""Every piece in the three graphics: triangles, and how far media and baja stray from alta (both ways, millimetres).
CALIDAD=<q> <env of the scene> blender -b --factory-startup --python calidades.py -- guardar <tag>     keeps salida/calidad/<tag>_<q>.blend, one mesh per piece
blender -b --factory-startup --python calidades.py -- comparar <tag> ..."""
import sys, os, json, math; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
OUT = os.path.join(HERE, "salida", "calidad"); os.makedirs(OUT, exist_ok=True); a = sys.argv[sys.argv.index("--") + 1:]
if a[0] == "guardar":
    import piezas, escena as S; bpy.ops.wm.read_factory_settings(use_empty=True)
    if a[1].startswith("sala"): import sala; sala.sala(); sala.muebles()
    elif a[1] == "clase": import clase; clase.clase()
    elif a[1].startswith("almacen"): import almacen; almacen.maniqui = lambda *q, **k: None; almacen.cuarto(); almacen.muebles(1.0)
    else: S.building(); S.counter(); S.furniture()
    from mathutils import Matrix; spots = [[o["pieza"], *(round(v, 4) for v in o.location), round(math.degrees(o.rotation_euler.z), 3), o.users_collection[0].name] for o in bpy.data.objects if "pieza" in o and o.users_collection]
    json.dump(spots, open(os.path.join(OUT, a[1] + "_lugares.json"), "w"))
    for k, o in S.MESH.items(): o.data["luces"] = [list(l) for l in o.get("luces", [])]; o.data["pieza"] = k; o.data.name = k; o.data.use_fake_user = True
    bpy.data.libraries.write(os.path.join(OUT, f"{a[1]}_{piezas.CALIDAD}.blend"), {o.data for o in S.MESH.values()})
else:
    import numpy as np
    from mathutils.bvhtree import BVHTree
    from mathutils import Vector
    R, seen = {}, set()
    for tag in a[1:]:
        me = {}
        for q in ("alta", "media", "baja"):
            with bpy.data.libraries.load(os.path.join(OUT, f"{tag}_{q}.blend")) as (src, dst): dst.meshes = list(src.meshes)
            for m in dst.meshes: me.setdefault(m["pieza"], {})[q] = m
        for k, d in me.items():
            h = (k, len(d["alta"].vertices), tuple(round(c, 3) for v in list(d["alta"].vertices)[-3:] for c in v.co), round(max(v.co.z for v in d["alta"].vertices), 3))
            if h in seen: continue
            seen.add(h); tri = {q: sum(len(p.vertices) - 2 for p in m.polygons) for q, m in d.items()}; T = {q: BVHTree.FromPolygons([v.co for v in m.vertices], [tuple(p.vertices) for p in m.polygons]) for q, m in d.items()}; far = {}
            for q in ("media", "baja"):
                w = []
                for x, y in ((q, "alta"), ("alta", q)):
                    d[x].calc_loop_triangles(); P = [v.co for v in d[x].vertices] + [sum((d[x].vertices[i].co for i in t.vertices), Vector()) / 3 for t in d[x].loop_triangles]; P = P[::max(1, len(P) // 5000)]; w += [T[y].find_nearest(v)[3] for v in P]
                far[q] = (round(max(w) * 1000, 1), round(float(np.percentile(w, 99)) * 1000, 1))
            R[k if k not in R else tag + "_" + k] = {"tris": tri, "mm": far}
    json.dump(R, open(os.path.join(OUT, "calidades.json"), "w"), indent=1); tot = {q: sum(r["tris"][q] for r in R.values()) for q in ("alta", "media", "baja")}; print("PIEZAS", len(R), "TRIS", tot)
    for q in ("media", "baja"): print("LEJOS", q, sorted(((r["mm"][q], k) for k, r in R.items()), reverse=True)[:12])
    print("PESADAS", sorted(((r["tris"]["baja"], r["tris"]["media"], r["tris"]["alta"], k) for k, r in R.items()), reverse=True)[:14])
