"""The game's own people beside the furniture, for scale (read-only copies from the character files; not part of the hall)."""
import bpy, math, os
from mathutils import Matrix, Vector
BASE = r"E:\GremioAventureros\herramientas\blender\salida\Armaduras"
HAIR = r"E:\GremioAventureros_v025\Juego\Assets\Resources\Personajes"
WHO = {  # files to dress the body with, hair, its colour
    "recepcionista": (["uniforme_arriba_f", "uniforme_falda_f", "uniforme_zapatos_f"], "pelo_media_melena_f", (.62, .30, .14)),
    "caballera": (["placas_caballero_f"], None, None),
    "arquera": (["arquera_comun_f"], "pelo_trenzas_f", (.85, .62, .30)),
    "jefe": (["tunica_trabajo_m", "uniforme_pantalon_m", "uniforme_zapatos_m"], "pelo_melena_m", (.20, .13, .10)),
}
SPOTS = [("caballera", 2.05, 2.3, 215), ("arquera", 7.15, 7.25, 90), ("recepcionista", -2.15, 12.72, 0), ("jefe", .70, 10.15, 178)]


def person(who, x, y, turn, col, arms=70):
    files, hair, tint = WHO[who]; keep = []; rig = None
    for f in files:
        with bpy.data.libraries.load(os.path.join(BASE, f + ".blend")) as (src, dst): dst.objects = list(src.objects)
        for o in dst.objects:
            if not o or o.type not in ("MESH", "ARMATURE"): continue
            if o.name.startswith("humano_") and f != files[0]: continue
            if o.type == "MESH" and not o.name.startswith("humano_") and not any(k in o.name for k in ("uniforme", "placas", "arquera", "tunica")): continue
            if "placas_falda" in o.name: continue
            col.objects.link(o); o.hide_render = False; keep.append(o)
            if o.type == "ARMATURE" and not rig: rig = o
    if hair:
        before = set(bpy.data.objects); bpy.ops.import_scene.fbx(filepath=os.path.join(HAIR, hair + ".fbx"))
        for o in set(bpy.data.objects) - before:
            for c in list(o.users_collection): c.objects.unlink(o)
            col.objects.link(o)
            if o.type != "MESH": o.hide_render = True; continue
            keep.append(o); o["pelo"] = 1; o.matrix_world = Matrix.Rotation(math.pi, 4, "Z") @ o.matrix_world
            for m in o.data.materials:
                n = m.node_tree; b = n.nodes.get("Principled BSDF"); l = b.inputs["Base Color"].links
                if l: s = l[0].from_socket; q = n.nodes.new("ShaderNodeVectorMath"); q.operation = "MULTIPLY"; q.inputs[1].default_value = tint; n.links.new(s, q.inputs[0]); n.links.new(q.outputs[0], b.inputs["Base Color"])
                b.inputs["Roughness"].default_value = .45
    bpy.context.view_layer.update(); M = Matrix.Translation((x, y, 0)) @ Matrix.Rotation(math.radians(turn), 4, "Z")
    for s, side in ((1, "Left"), (-1, "Right")):
        for bone, ax, deg in (("UpperArm", "Y", s * arms), ("LowerArm", "X", -14)):
            pb = rig.pose.bones[side + bone]; h = pb.head.copy(); pb.matrix = Matrix.Translation(h) @ Matrix.Rotation(math.radians(deg), 4, ax) @ Matrix.Translation(-h) @ pb.matrix; bpy.context.view_layer.update()
    W = {}
    for o in keep:
        if o.type == "MESH":
            for m in o.modifiers:
                if m.type == "ARMATURE" and "pelo" not in o: m.object = rig
        w = o.matrix_world.copy(); W[o] = w
    for o, w in W.items(): o.parent = None; o.matrix_world = M @ w
    bpy.context.view_layer.update(); body = [o for o in keep if o.name.startswith("humano_") and o.type == "MESH"][0]
    z = [(body.matrix_world @ Vector(c)).z for c in body.bound_box]; print("FIGURA", who, "alto", round(max(z) - min(z), 3), "pies", round(min(z), 3))


def people(spots=SPOTS):
    c = bpy.data.collections.new("Figuras"); bpy.context.scene.collection.children.link(c)
    for s in spots: person(*s, c)
