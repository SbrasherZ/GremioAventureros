"""Heavy steel breastplate, second take, built live through the Blender MCP to compare with
armadura_peto.py (which it reuses: envelope shell, plane cuts, lames, straps, weights, shape keys).

    blender --background --factory-startup --python armadura_peto_mcp.py

What changes against armadura_peto.py, found by looking at the live viewport:
- rolled rims: every visible plate edge turns outward as a lip in the lighter edge steel, the way
  real plate is finished (the old plates ended in a flat cut);
- clean toon bands: edges sharper than SHARP_DEG split the normals, so plate faces no longer
  average with their rims (that averaging made the dark smudges along every edge), and the
  pectoral crease is gone (it read as a stain, the chest cut already marks the pectorals);
- Poly Haven steel and leather textures (CC0, see Juego/Assets/Terceros/LEEME.md) break up the
  flat toon tones a little on the review sheet.
Out: salida/Armaduras/peto_pesado_mcp_m.blend/.fbx, docs/galeria/personajes/peto_pesado_mcp.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
from mathutils import Vector  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto as pa  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import personajes_vroid_galeria as vg  # noqa: E402

NAME = "peto_pesado_mcp_m"
SHEET = os.path.join(pg.GAL, "peto_pesado_mcp.png")

# ------------------------------------------------------------------ tuning (metres, on top of armadura_peto)
GRID = dict(sectors=36, dz=0.022)      # coarser shell: the rims pay for themselves in tris
PECS_CREASE = 0.0                      # no pectoral crease (it shaded as a stain)
ROLL = (0.005, 0.005)                  # lip: out along the plate normal, out past the edge
SEAM_KEEP = 0.03                       # no lip on side-seam edges (they tuck under the straps)
GORGET_SMOOTH = 12                     # plan-view relax passes on the gorget
GORGET_DROP = 0.035                    # gorget top slopes down this much at the throat
SHARP_DEG = 40.0                      # normals split at sharper edges (rims, lips)
TEX_DIR = os.path.join(DIR, "descargas", "polyhaven")
# material -> (Poly Haven map, overlay strength): steel takes the scratches of the roughness map
TEXTURES = {"acero": ("blue_metal_plate_Rough_1k.jpg", 0.35),
            "acero_borde": ("blue_metal_plate_Rough_1k.jpg", 0.25),
            "cuero": ("brown_leather_Diffuse_1k.jpg", 0.6)}
TEX_SCALE = 3.0            # repeats per metre (box projection in object space)
# back plate: shoulder-blade swells and a low spine ridge, like the chest (gaussians, metres)
BACK = dict(blade=0.012, x=0.075, z=1.36, wx=0.05, wz=0.07, spine=0.006, w=0.016)


def sculpt_back(bm):
    b = BACK
    g = lambda d, w: math.exp(-(d / w) ** 2)  # noqa: E731
    for v in bm.verts:
        x, y, z = v.co
        if y < pa.SEAM_Y:
            continue
        d = b["blade"] * g(abs(x) - b["x"], b["wx"]) * g(z - b["z"], b["wz"])
        d += b["spine"] * g(x, b["w"]) * (pa.RIDGE["z"][0] <= z <= pa.RIDGE["z"][1])
        v.co += v.normal * d


def textured(m):
    """Overlay a Poly Haven map on the toon tone (box-projected, the plates have no UVs)."""
    fname, k = TEXTURES[m.name.split(".")[0]]
    nt = m.node_tree
    ramp = next(n for n in nt.nodes if n.type == "VALTORGB")
    emi = next(n for n in nt.nodes if n.type == "EMISSION")
    tc = nt.nodes.new("ShaderNodeTexCoord")
    mp = nt.nodes.new("ShaderNodeMapping")
    mp.inputs["Scale"].default_value = (TEX_SCALE,) * 3
    tex = nt.nodes.new("ShaderNodeTexImage")
    tex.image = bpy.data.images.load(os.path.join(TEX_DIR, fname), check_existing=True)
    tex.projection, tex.projection_blend = "BOX", 0.3
    mix = nt.nodes.new("ShaderNodeMix")
    mix.data_type, mix.blend_type = "RGBA", "OVERLAY"
    mix.inputs["Factor"].default_value = k
    nt.links.new(tc.outputs["Object"], mp.inputs["Vector"])
    nt.links.new(mp.outputs["Vector"], tex.inputs["Vector"])
    nt.links.new(ramp.outputs["Color"], mix.inputs["A"])
    nt.links.new(tex.outputs["Color"], mix.inputs["B"])
    nt.links.new(mix.outputs["Result"], emi.inputs["Color"])
    return m


def rounded(bm):
    """The fitted gorget follows the neck skin and comes out boxy: relax it in plan (x, y only),
    then scale it back out in plan to its old mean radius (corners round off, flats move out)."""
    c = sum((v.co for v in bm.verts), Vector()) / len(bm.verts)
    rad = lambda: sum(math.hypot(v.co.x - c.x, v.co.y - c.y) for v in bm.verts)  # noqa: E731
    r0 = rad()
    for _ in range(GORGET_SMOOTH):
        bmesh.ops.smooth_vert(bm, verts=bm.verts[:], factor=0.5, use_axis_x=True, use_axis_y=True,
                              use_axis_z=False)
    k = r0 / rad()
    z0 = min(v.co.z for v in bm.verts)
    h = max(v.co.z for v in bm.verts) - z0
    ry = max(c.y - v.co.y for v in bm.verts)
    for v in bm.verts:
        v.co.x = c.x + (v.co.x - c.x) * k
        v.co.y = c.y + (v.co.y - c.y) * k
        front = max(0.0, (c.y - v.co.y) / ry)        # 1 at the throat, 0 from the sides back
        v.co.z -= GORGET_DROP * front * (v.co.z - z0) / h


def roll(bm, top_tucked):
    """Turn the plate's open edges outward as a lip (new faces in the edge-steel slot). Side seams
    stay flat; lames keep their top edge flat too, since it hides under the plate above."""
    bm.normal_update()
    zs = [v.co.z for v in bm.verts]
    zmid = (min(zs) + max(zs)) / 2

    def keep(e):
        a, b = e.verts
        c = (a.co + b.co) / 2
        if abs(c.y - pa.SEAM_Y) < SEAM_KEEP and abs(c.x) > 0.1:
            return False
        return not (top_tucked and c.z > zmid)

    edges = [e for e in bm.edges if e.is_boundary and keep(e)]
    out, nrm = {}, {}
    for e in edges:
        c = e.link_faces[0].calc_center_median()
        for v in e.verts:
            t = v.co - c
            t -= v.normal * t.dot(v.normal)
            out[v] = out.get(v, Vector()) + t.normalized()
            nrm[v] = v.normal.copy()
    r = bmesh.ops.extrude_edge_only(bm, edges=edges)
    for x in r["geom"]:
        if isinstance(x, bmesh.types.BMVert):
            ov = next(e.other_vert(x) for e in x.link_edges if e.other_vert(x) in out)
            x.co = ov.co + nrm[ov] * ROLL[0] + out[ov].normalized() * ROLL[1]
        elif isinstance(x, bmesh.types.BMFace):
            x.material_index = 1


def sharpen(ob):
    """Smooth shading split at edges sharper than SHARP_DEG (exported as FBX smoothing)."""
    bm = bmesh.new()
    bm.from_mesh(ob.data)
    lim = math.radians(SHARP_DEG)
    for e in bm.edges:
        e.smooth = not (e.is_manifold and e.calc_face_angle(0) > lim)
    for f in bm.faces:
        f.smooth = True
    bm.to_mesh(ob.data)
    bm.free()


def build(body_obj, rig):
    pa.GRID = GRID
    pa.PECS = dict(pa.PECS, crease=PECS_CREASE)
    body = ap.Body(body_obj)
    mats = [textured(pa.toon_mat(n)) for n in ("acero", "acero_borde", "cuero")]
    shell = pa.shell_grid(body, pa.EASE)
    pa.sculpt(shell)
    sculpt_back(shell)
    shell.normal_update()
    parts = [("pecho", True, pa.CHEST_CUT, None)]
    top = pa.CHEST_CUT
    for i, h in enumerate(pa.LAME_H):
        bot = (top[0] - h, top[1] - h)
        parts.append(("lama%d" % i, True, bot, (top[0] + pa.LAME_TUCK, top[1] + pa.LAME_TUCK)))
        top = bot
    parts += [("espaldar", False, pa.BACK_BOTTOM, None),
              ("espaldar_lama", False, pa.BACK_LAME[0], pa.BACK_LAME[1])]
    objs = []
    for n, f, b, t in parts:
        bm = pa.plate(shell, n, f, b, t, armholes=n in ("pecho", "espaldar"))
        roll(bm, top_tucked="lama" in n)
        objs.append(pa.to_object(bm, n, mats))
    shell.free()
    bm = pa.gorget(body)
    rounded(bm)
    roll(bm, top_tucked=False)
    objs.append(pa.to_object(bm, "gola", mats))
    for ob in objs:
        pa.harden(ob)
    with bpy.context.temp_override(active_object=objs[0], selected_editable_objects=objs, object=objs[0]):
        bpy.ops.object.join()
    plates = objs[0]
    det = pa.details(plates, mats)
    with bpy.context.temp_override(active_object=plates, selected_editable_objects=[plates, det], object=plates):
        bpy.ops.object.join()
    plates.name = plates.data.name = NAME
    sharpen(plates)
    pa.skin_from_body(plates, body_obj, rig)
    keys = pa.copy_body_keys(plates, body_obj, rig)
    print("peto mcp: %d verts, %d tris, %d keys" % (len(plates.data.vertices),
          sum(len(p.vertices) - 2 for p in plates.data.polygons), len(keys)))
    return plates


def main(check=True):
    """Build, save, review sheet, export. check=False skips the FBX re-import (it resets the file,
    which a live MCP session must not do)."""
    os.makedirs(ap.OUT, exist_ok=True)
    body_obj, rig = vg.open_sex("m")
    ob = build(body_obj, rig)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    lines = [pa.outline(ob, pa.OUTLINE[0]), pa.outline(body_obj, pa.OUTLINE[1])]
    for md in lines:
        md.show_viewport = False      # render only: the poke check evaluates the viewport stack
    tiles = os.path.join(ap.OUT, "_tiles_peto_mcp")
    os.makedirs(tiles, exist_ok=True)
    views = [("frente", 0), ("tres cuartos", -35), ("perfil", -90), ("espalda", 180)]
    body_obj.hide_render = True
    rows = [[ap.tile(rig, rz, "peto " + lab, os.path.join(tiles, "s%d.png" % i), 1.3, 0.75)
             for i, (lab, rz) in enumerate(views)]]
    body_obj.hide_render = False
    line = []
    for i, (lab, fn, rz) in enumerate([("puesto frente", pg.pose_arms_down, 0),
                                       ("puesto tres cuartos", pg.pose_arms_down, -35),
                                       ("puesto espalda", pg.pose_arms_down, 180),
                                       ("brazos arriba", pg.pose_overhead, -35)]):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        print("poke %-20s body verts through / covered: %d / %d" % ((lab,) + pa.poke(body_obj, ob)))
        line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "w%d.png" % i), 1.22, 1.25))
    rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, SHEET)
    for md in lines:
        md.id_data.modifiers.remove(md)
    ob.data.materials.pop()
    fbx = os.path.join(ap.OUT, NAME + ".fbx")
    ap.export(rig, [ob], fbx)
    if check:
        ap.verify(fbx, [NAME])


if __name__ == "__main__":
    main()
