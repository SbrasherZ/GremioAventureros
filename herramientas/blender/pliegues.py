"""Fine folds baked to a normal map (author 2026-11-24: yes to baking the small folds of a denser cloth run onto the
game mesh, so the garment reads as cloth without more triangles). Works on a saved garment .blend from tela_base.py
(tela_base_f, tunica_maga_f, ...):

    blender --background --factory-startup --python pliegues.py -- tunica_maga_f

1. UV: a second layer `UVPack`, the world UVs (1 unit = 1 m) packed into 0..1 at one scale (`uv_escala` on the object:
   UV units per metre). The linen weave keeps tiling on `UVMap`.
2. High: the garment subdivided once settles again in the T pose with a little slack and soft compression and
   bending (`BAKE`): the cloth buckles into small folds. Only the fine part is kept (the move minus its smoothed
   self), so the silhouette stays the game mesh's.
3. Cycles bakes the tangent normal high -> low (selected to active, short rays) to
   salida/Armaduras/texturas/<name>_pliegues_nor.png, and the material blends it with the weave normal.
Unity (not wired yet): the folds need their own UV (URP Lit: main normal on UV0 = UVPack, the weave as the detail
normal with tiling rep / uv_escala).
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import tela_base as tb  # noqa: E402
from tela_base import smoothstep  # noqa: E402

BAKE = dict(
    subdiv=1,            # the high mesh: 4x the faces of the game mesh
    frames=24,
    tension=15.0,
    compression=1.0,     # soft in compression: the cloth buckles instead of shrinking
    bending=0.12,        # linen; the game mesh's drape used 1.0 (with 0.2 the hem crumpled like silk)
    slack=0.03,          # extra length on the free cloth: what buckles into the folds
    keep=12,             # rounds of neighbour mean taken off the move: only folds finer than that stay
    res=2048,
    extrusion=0.008,     # m: ray start over the low surface (the folds are a few mm)
    ray=0.014,
    margin=16,           # px, EXTEND
    samples=4,
    strength=1.0,        # normal map strength of the folds in the material
)
UV_MARGIN = 0.004        # packed UV island margin (0..1 units; ~8 px at 2048)
TEX = os.path.join(tb.ap.OUT, "texturas")


def pack_uv(ob):
    """UVPack: the world UVs packed into 0..1 at one scale. Returns UV units per metre."""
    me = ob.data
    if "UVPack" in me.uv_layers:
        me.uv_layers.remove(me.uv_layers["UVPack"])
    src = me.uv_layers["UVMap"]
    dst = me.uv_layers.new(name="UVPack")
    n = len(src.data)
    a = np.zeros(n * 2)
    src.data.foreach_get("uv", a)
    dst.data.foreach_set("uv", a)
    me.uv_layers.active = dst
    bpy.context.view_layer.objects.active = ob
    for o in bpy.context.view_layer.objects:
        o.select_set(o is ob)
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.mesh.select_all(action="SELECT")
    bpy.ops.uv.select_all(action="SELECT")
    bpy.ops.uv.pack_islands(rotate=True, scale=True, margin=UV_MARGIN)
    bpy.ops.object.mode_set(mode="OBJECT")
    src, dst = me.uv_layers["UVMap"], me.uv_layers["UVPack"]     # edit mode reallocates the layers
    b = np.zeros(n * 2)
    dst.data.foreach_get("uv", b)
    A, B = a.reshape(-1, 2), b.reshape(-1, 2)
    area = lambda U: sum(abs(np.cross(U[p.loop_indices[1]] - U[p.loop_indices[0]],  # noqa: E731
                                      U[p.loop_indices[2]] - U[p.loop_indices[0]])) for p in me.polygons)
    s = math.sqrt(area(B) / area(A))
    me.uv_layers.active = src
    ob["uv_escala"] = s
    print("UVPack: %.3f unidades de UV por metro (%.0f px/m a %d)" % (s, s * BAKE["res"], BAKE["res"]))
    return s


def high(ob, body):
    """The garment's basis subdivided, settled again with slack: returns the high object."""
    me = ob.data.copy()
    h = bpy.data.objects.new(ob.name + "_alto", me)
    bpy.context.scene.collection.objects.link(h)
    if me.shape_keys:
        h.shape_key_clear()
    m = h.modifiers.new("sub", "SUBSURF")
    m.levels = m.render_levels = BAKE["subdiv"]
    m.subdivision_type = "SIMPLE"   # Catmull-Clark rounded the surface away from the low: gradient bands, rays
                                    # missing at the open edges (coloured specks); flat splits keep it the low's
    dg = bpy.context.evaluated_depsgraph_get()
    hm = bpy.data.meshes.new_from_object(h.evaluated_get(dg), preserve_all_data_layers=True, depsgraph=dg)
    h.modifiers.clear()
    h.data = hm
    X0 = np.array([v.co for v in hm.vertices])
    lib = np.array([d.color[0] for d in hm.color_attributes[tb.at.FREE_ATTR].data])
    arm = {g.index for g in h.vertex_groups if any(k in g.name for k in tb.al.ARM_BONES)}
    armw = np.array([sum(x.weight for x in v.groups if x.group in arm) for v in hm.vertices])
    pin = np.maximum(smoothstep(tb.PIN_Z[0], tb.PIN_Z[1], X0[:, 2]), smoothstep(tb.PIN_ARM[0], tb.PIN_ARM[1], armw))
    pin[(lib > 1e-3) & (armw < 0.5)] = 0.0       # skirt free; bell sleeves (libre, arm) stay as they are
    sk = dict(tb.SIM, frames=BAKE["frames"], tension=BAKE["tension"], bending=BAKE["bending"],
              slack=tb.SIM["slack"] + BAKE["slack"])
    coll = body.modifiers.new("Collision", "COLLISION")
    body.collision.thickness_outer = tb.SIM["body_out"]
    body.collision.cloth_friction = tb.SIM["friction"]
    tb.SEAM[:] = []
    X = drape_soft(h, body, X0, pin, sk)
    body.modifiers.remove(coll)
    # only the fine part of the move: the large one would make the high leave the low (rays miss, skewed folds)
    E = np.array([e.vertices[:] for e in hm.edges])
    deg = np.bincount(E.ravel(), minlength=len(X0)).astype(float)
    D = X - X0
    S = D.copy()
    for _ in range(BAKE["keep"]):
        acc = np.zeros_like(S)
        np.add.at(acc, E[:, 0], S[E[:, 1]])
        np.add.at(acc, E[:, 1], S[E[:, 0]])
        S = 0.5 * S + 0.5 * acc / np.maximum(deg, 1)[:, None]
    F = D - S
    hm.vertices.foreach_set("co", (X0 + F).ravel())
    hm.update()
    f = np.linalg.norm(F, axis=1)
    print("alto: %d vertices, pliegue fino p50 %.1f p99 %.1f max %.1f mm" % (len(X0), *(np.percentile(f, [50, 99]) * 1000),
                                                                       f.max() * 1000))
    return h


def drape_soft(h, body, X0, pin, sk):
    """tb.drape's run with soft compression (buckling), on an object without keys."""
    scene = bpy.context.scene
    scene.render.fps, scene.render.fps_base = sk["fps"], 1.0     # book §19.7
    g = h.vertex_groups.get("pin") or h.vertex_groups.new(name="pin")
    for i in np.where(pin > 1e-3)[0]:
        g.add([int(i)], float(pin[i]), "REPLACE")
    m = h.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.shear_stiffness = sk["tension"]
    s.compression_stiffness = BAKE["compression"]
    s.bending_stiffness = sk["bending"]
    sl = h.vertex_groups.new(name="slack")
    w = 1 - smoothstep(tb.SLACK_Z[0], tb.SLACK_Z[1], X0[:, 2])
    for i in np.where(w > 1e-3)[0]:
        sl.add([int(i)], float(w[i]), "REPLACE")
    s.vertex_group_shrink = "slack"
    s.shrink_min, s.shrink_max = sk["taut"], -sk["slack"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    m.point_cache.frame_start, m.point_cache.frame_end = 1, sk["frames"]
    for f in range(1, sk["frames"] + 1):
        scene.frame_set(f)
    ev = h.evaluated_get(bpy.context.evaluated_depsgraph_get())
    X = np.array([v.co for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    h.modifiers.remove(m)
    scene.frame_set(1)
    return X


def bake(ob, hi, name):
    """Tangent normal high -> low on UVPack, saved as PNG."""
    scene = bpy.context.scene
    old_engine = scene.render.engine
    # only low and high in the render: Cycles loads every image of the scene (body textures, sky) before baking and
    # hung or crashed there (ImageManager::device_load_builtin)
    hidden = [o for o in scene.objects if o not in (ob, hi) and not o.hide_render]
    for o in hidden:
        o.hide_render = True
    world, scene.world = scene.world, None
    scene.render.engine = "CYCLES"
    scene.cycles.device = "CPU"
    scene.cycles.samples = BAKE["samples"]
    img = bpy.data.images.new(name + "_pliegues_nor", BAKE["res"], BAKE["res"], alpha=False)
    img.colorspace_settings.name = "Non-Color"
    nodes = []
    for mat in ob.data.materials:
        n = mat.node_tree.nodes.new("ShaderNodeTexImage")
        n.image = img
        mat.node_tree.nodes.active = n
        nodes.append((mat, n))
    me = ob.data
    me.uv_layers.active = me.uv_layers["UVPack"]
    for o in bpy.context.view_layer.objects:
        o.select_set(o in (ob, hi))
    bpy.context.view_layer.objects.active = ob
    b = scene.render.bake
    b.margin, b.margin_type = BAKE["margin"], "EXTEND"
    r = bpy.ops.object.bake(type="NORMAL", normal_space="TANGENT", use_selected_to_active=True,
                            cage_extrusion=BAKE["extrusion"], max_ray_distance=BAKE["ray"], use_clear=True)
    me.uv_layers.active = me.uv_layers["UVMap"]
    for mat, n in nodes:
        mat.node_tree.nodes.remove(n)
    os.makedirs(TEX, exist_ok=True)
    path = os.path.join(TEX, name + "_pliegues_nor.png")
    img.filepath_raw = path
    img.file_format = "PNG"
    img.save()
    scene.render.engine = old_engine
    scene.world = world
    for o in hidden:
        o.hide_render = False
    px =np.array(img.pixels[:]).reshape(-1, 4)[:, :3]
    flat = np.abs(px - (0.5, 0.5, 1.0)).max(1) < 0.02
    print("horneado %s: %s, %.0f %% de pixeles planos" % (r, path, 100 * flat.mean()))
    return path


def wire(ob, path):
    """The folds in the material: world normal = folds + weave - geometry (both tangent maps on their own UVs)."""
    for mat in ob.data.materials:
        nt = mat.node_tree
        L = nt.links.new
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        weave = next(n for n in nt.nodes if n.type == "NORMAL_MAP")
        weave.uv_map = "UVMap"
        uv = nt.nodes.new("ShaderNodeUVMap")
        uv.uv_map = "UVPack"
        t = nt.nodes.new("ShaderNodeTexImage")
        t.image = bpy.data.images.load(path, check_existing=True)
        t.image.colorspace_settings.name = "Non-Color"
        L(uv.outputs["UV"], t.inputs["Vector"])
        nm = nt.nodes.new("ShaderNodeNormalMap")
        nm.uv_map = "UVPack"
        nm.inputs["Strength"].default_value = BAKE["strength"]
        L(t.outputs["Color"], nm.inputs["Color"])
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        add = nt.nodes.new("ShaderNodeVectorMath")
        add.operation = "ADD"
        sub = nt.nodes.new("ShaderNodeVectorMath")
        sub.operation = "SUBTRACT"
        nrm = nt.nodes.new("ShaderNodeVectorMath")
        nrm.operation = "NORMALIZE"
        L(nm.outputs["Normal"], add.inputs[0])
        L(weave.outputs["Normal"], add.inputs[1])
        L(add.outputs["Vector"], sub.inputs[0])
        L(geo.outputs["Normal"], sub.inputs[1])
        L(sub.outputs["Vector"], nrm.inputs[0])
        L(nrm.outputs["Vector"], bsdf.inputs["Normal"])


def run(name):
    path = os.path.join(tb.ap.OUT, name + ".blend")
    bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects[name]
    body = next(o for o in bpy.data.objects if o.type == "MESH" and o is not ob and o.data.shape_keys
                and "Bust_Max" in o.data.shape_keys.key_blocks)
    tb.pg.reset_pose(ob.parent)
    for k in ob.data.shape_keys.key_blocks[1:]:
        k.value = 0.0
    for k in body.data.shape_keys.key_blocks[1:]:
        k.value = 0.0
    pack_uv(ob)
    hi = high(ob, body)
    p = bake(ob, hi, name)
    bpy.data.objects.remove(hi)
    wire(ob, p)
    bpy.ops.wm.save_as_mainfile(filepath=path)
    print("guardado", path)


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    run((sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else ["tunica_maga_f"])[0])
