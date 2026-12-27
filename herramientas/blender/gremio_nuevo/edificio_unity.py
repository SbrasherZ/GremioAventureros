"""The empty building as the game takes it: Juego/Assets/Resources/GremioNuevo/{alta,media,baja}/<piece>.fbx, edificio.json (what stands where, in the game's axes), materiales and textures.
blender -b --factory-startup --python edificio_unity.py -- <alta|media|baja>     after calidades.py guardar (calidad_todo.sh). `alta` also writes edificio.json and the textures of the three.
Four rooms meet here for the first time, so the outer half of a wall two rooms share is pressed flat on its middle line; the storage's walls stop at 3.2 m; doors lose their shut leaves (the game has none yet) and the entrance's two go apart."""
import sys, os, json, math, shutil; HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
import bpy
from mathutils import Matrix, Vector
Q = sys.argv[-1]; os.environ.update(CALIDAD=Q, ESTILO="A", MODO="vacio"); import edificio
SRC = os.path.join(HERE, "salida", "calidad"); ENT = os.path.join(HERE, "salida", "entrega")
OUT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "Juego", "Assets", "Resources", "GremioNuevo")); os.makedirs(os.path.join(OUT, Q), exist_ok=True); bpy.ops.wm.read_factory_settings(use_empty=True)
T, R = Matrix.Translation, lambda a: Matrix.Rotation(math.radians(a), 4, "Z")
ROOMS = {"salon1": T((0, 0, 0)), "sala1": T((9, .5, 0)) @ R(-90), "clase": T((9, 9.5, 0)) @ R(-90), "almacen1": T((-.5, 14, 0))}
KIND = {"salon1": "Reception", "sala1": "BossOffice", "clase": "ClassRoom", "almacen1": "Storage"}
GIVEN = {"FarolPared", "CirculoInvocacion", "CristalVocacion"}   # what the building brings besides walls and roof; the class emblems too
STORE_TOP, GABLE = 3.2, .19
hinge = lambda s: T((s * 1.40, .33, 0)) @ R(s * 78)


def islands(me):
    up = list(range(len(me.vertices)))
    def root(i):
        while up[i] != i: up[i] = up[up[i]]; i = up[i]
        return i
    for e in me.edges: a, b = map(root, e.vertices); up[a] = b
    out = {}
    for i in range(len(up)): out.setdefault(root(i), []).append(i)
    return out.values()


def keep(me, vs):
    import bmesh
    b = bmesh.new(); b.from_mesh(me); b.verts.ensure_lookup_table(); s = set(vs); bmesh.ops.delete(b, geom=[v for v in b.verts if v.index not in s], context="VERTS"); b.to_mesh(me); b.free(); me.update()


def leaves(me, name):
    """Vertices of the shut leaf (inner doors), or {side: vertices} of the entrance's two."""
    b = .60 if "puerta" in name else .90; z1 = 2.40 if "puerta" in name else 2.90; shut, side = [], {1: [], -1: []}
    for g in islands(me):
        c = [me.vertices[i].co for i in g]; x0, x1, y0, y1, zt = min(v.x for v in c), max(v.x for v in c), min(v.y for v in c), max(v.y for v in c), max(v.z for v in c)
        if "entrada" in name:
            s = 1 if x0 + x1 > 0 else -1; q = [hinge(s).inverted() @ v for v in c]
            if all(abs(v.y) < .10 and -1.40 < s * v.x < .03 for v in q): side[s] += g
        elif x0 >= -b - .001 and x1 <= b + .001 and zt <= z1 and (y0 + y1) / 2 < -.13 and y1 - y0 < .12: shut += g
    return side if "entrada" in name else shut


pieces, scene, done = {}, [], {}
lib = {}
for tag in ROOMS:
    with bpy.data.libraries.load(os.path.join(SRC, f"{tag}_{Q}.blend")) as (src, dst): dst.meshes = list(src.meshes)
    lib[tag] = {m["pieza"]: m for m in dst.meshes}


def export(name, me):
    me.transform(R(180)); me.update()   # FBX to Unity turns a piece half a turn: this undoes it, so (x, y, z) here is (x, z, y) there
    o = bpy.data.objects.new(name, me); bpy.context.scene.collection.objects.link(o); w = o.modifiers.new("n", "WEIGHTED_NORMAL"); w.keep_sharp, w.weight = True, 60
    for i, m in enumerate(me.materials):
        n = m.name.split(".")[0]; me.materials[i] = bpy.data.materials.get("U_" + n) or bpy.data.materials.new("U_" + n)
    bpy.ops.object.select_all(action="DESELECT"); o.select_set(True); bpy.context.view_layer.objects.active = o
    bpy.ops.export_scene.fbx(filepath=os.path.join(OUT, Q, name + ".fbx"), use_selection=True, axis_forward="-Z", axis_up="Y", apply_scale_options="FBX_SCALE_ALL", bake_space_transform=True, use_mesh_modifiers=True, colors_type="SRGB", mesh_smooth_type="OFF", add_leaf_bones=False)
    pieces[name] = {"tris": sum(len(p.vertices) - 2 for p in me.polygons), "mats": [m.name[2:] for m in me.materials]}; bpy.data.objects.remove(o)


def place(tag, name, x, y, z, turn, group):
    if tag == "salon1" and name == "Chimenea": return   # bought and placed by the player
    if group == "Muebles" and name not in GIVEN and not name.startswith("Emblema"): return
    M = ROOMS[tag] @ T((x, y, z)) @ R(turn); p = M.translation; wall = name.startswith("Muro"); ys, zs = None, None
    if name == "Muro_hogar_4m_0":
        for dy in (-1, 1): place(tag, "Muro_liso_2m_0", x, y + dy, z, turn, group)
        return
    if wall and (abs(p.x - 9) < .01 or (tag == "salon1" and p.y > 13.9 and -6 < p.x < 3) or (tag == "almacen1" and abs(p.y - 14) < .01) or (tag in ("sala1", "clase") and abs(p.y - 5) < .01)): ys = 0.0
    if name == "Hastial" and p.x > 0: ys = GABLE
    if wall and tag == "almacen1": zs = STORE_TOP
    me = lib[tag][name]
    base = done.setdefault((tag, name), next((done[t, n] for t, n in done if n == name and same(lib[t][n], me)), f"{tag}_{name}" if any(n == name for t, n in done) else name))
    v = base.replace(".", "_") + ("" if ys is None else "_m") + ("" if zs is None else "_b")
    if v not in pieces:
        me = me.copy()
        if wall and any(k in name for k in ("puerta", "porton", "entrada")):
            out = leaves(me, name)
            if isinstance(out, dict):
                for s in (1, -1):
                    leaf = me.copy(); keep(leaf, out[s]); leaf.transform(R(180) @ hinge(s).inverted()); export("HojaEntrada_" + ("izq" if s > 0 else "der"), leaf)
                out = out[1] + out[-1]
            print("HOJAS", v, len(out)); keep(me, set(range(len(me.vertices))) - set(out))
        for w in me.vertices:
            if ys is not None and w.co.y > ys: w.co.y = ys
            if zs is not None and w.co.z > zs: w.co.z = zs
        export(v, me)
    a = -math.degrees(M.to_euler().z)
    scene.append({"p": v, "x": round(p.x, 4), "y": round(p.z, 4), "z": round(p.y, 4), "g": round(a, 2), "s": KIND[tag], "t": group == "Techo" or name in ("Hastial",), "v": "ventana" in name})


lib["salon1"]["Piso"] = edificio.piso(1).finish(link=False).data   # without the hearth's apron: the hearth is the player's
lib["almacen1"]["FarolPared"] = lib["salon1"]["FarolPared"]


def same(a, b): return len(a.vertices) == len(b.vertices) and all((u.co - w.co).length < 2e-3 for u, w in list(zip(a.vertices, b.vertices))[:: max(1, len(a.vertices) // 60)])


idx = json.load(open(os.path.join(ENT, "indice_alta.json"), encoding="utf8"))["escenas"]
for tag in ROOMS:
    for n, x, y, z, turn, g in json.load(open(os.path.join(SRC, tag + "_lugares.json"))): place(tag, n, x, y, z, turn, g)
for x, turn in ((-3.104, 90), (3.104, -90)): place("almacen1", "FarolPared", x, 1.5, 0, turn, "Muebles")   # the empty storeroom has two lamps
if Q == "alta":
    json.dump({"piezas": scene}, open(os.path.join(OUT, "edificio.json"), "w"), separators=(",", ":"))
used = {m for p in pieces.values() for m in p["mats"]}; src = json.load(open(os.path.join(ENT, f"materiales_{Q}.json"), encoding="utf8")); mats = []; tex = os.path.join(OUT, "texturas"); os.makedirs(tex, exist_ok=True)
stem = lambda f: os.path.splitext(f)[0]
for n in sorted(used):
    if n in src["opacos"]:
        m = src["opacos"][n]; mats.append({"n": n, "r": m["tinte"][0], "g": m["tinte"][1], "b": m["tinte"][2], "rug": m["rugosidad"], "met": m["metal"], "base": stem(m.get("base", "")), "nor": stem(m.get("relieve", "")), "fr": m.get("fuerza_relieve", 0)})
        for k in ("base", "relieve"):
            if k in m and n != "Escudo": shutil.copyfile(os.path.join(ENT, "texturas", m[k]), os.path.join(tex, m[k]))
    elif n in src["luz"]: c, k = src["luz"][n]; mats.append({"n": n, "r": c[0], "g": c[1], "b": c[2], "luz": k})
    else: c = src["vidrio"][n]; mats.append({"n": n, "r": c[0], "g": c[1], "b": c[2], "vidrio": True})
json.dump({"materiales": mats}, open(os.path.join(OUT, f"materiales_{Q}.json"), "w"), separators=(",", ":"))
print("EDIFICIO", Q, len(pieces), "piezas", len(scene), "lugares", sum(pieces[s["p"]]["tris"] for s in scene), "tris", sorted(used))
