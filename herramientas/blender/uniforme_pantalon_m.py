"""School uniform trousers for humano_m, starting civil clothes (author 2026-11-25, borradores/uniforme_escolar.md):
VRoid Sakurada Fumiriya's trousers (one closed island) aligned bone by bone and fitted over the skin with tela_base's
no-skirt path. Fitted to the legs: no hull bridge (it would join the legs into a skirt) and no cloth run; weights
of the skin under them, creator keys by the cut. Common.

    blender --background --factory-startup --python uniforme_pantalon_m.py [-- mujer nosheet]

Out: salida/Armaduras/uniforme_pantalon_m.blend, docs/galeria/personajes/uniforme_pantalon_m.png. With "mujer": the
same trousers on humano_f cut to shorts at mid-thigh (the guild master's, author 2026-11-27), pantalon_corto_f.
"""
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_piernas as al  # noqa: E402
import femenina_brazos as fb  # noqa: E402
import femenina_piernas as fl  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402

MALE = "mujer" not in sys.argv
if MALE:
    tb.use_male()
H = 1.0 if MALE else 0.935     # crotch heights: humano_f 0.866 over humano_m 0.927
SHORT = None if MALE else 0.70     # z where the shorts end, mid-thigh
tb.SRC = os.path.join(DIR, "descargas", "vroid_cc0", "Sakurada Fumiriya.vrm")
tb.SRC_MAT = "Bottoms"
tb.NAME = "uniforme_pantalon_m" if MALE else "pantalon_corto_f"
tb.PUSH_Z = (1.70, 1.71, 1.72, 1.73) if MALE else (1.50, 1.51, 1.52, 1.53)    # no hull bridge on the trousers (it would join the legs); rows need a body
tb.drape = lambda ob, body, X0, pin, keys, sk=None: X0.copy()     # fitted to the legs: the cut is the shape
SHEET = os.path.join(pg.GAL, tb.NAME + ".png")
TILES = os.path.join(ap.OUT, "_tiles_" + tb.NAME)
ST = dict(tb.ST, skirt=False, tie_faces=4, subdiv=1, ease=0.004, folds=0.0005, cenido=0.0, loose=0.0,
          colour=(0.20, 0.21, 0.24), mat="uniforme_pantalon",     # charcoal grey (photos; navy like the vest read as one jumpsuit)
          fabric=dict(src="denim_fabric_06", rep=2.5, nor=1.0, mix=0.3), nipple=0.0)
tb.ST = ST


CROTCH = 0.95 * H        # humano_m: under this each trouser leg follows its own leg only
LEG_SPLIT = 0.85 * H     # under this no face joins the two legs
SCRAP_FACES = 30         # face islands smaller than this under SPLIT_FILL_FROM are scraps of VRoid's leg join
SPLIT_FILL_FROM = 0.30   # m: the leg rims closed above this (the hems' own open rims are below)
SPLIT_HALF_GAP = 0.004   # m: under LEG_SPLIT each leg's inner wall stays this far off the centre (skin is 10+ mm out)
CENTRE_X = 0.03          # m from the centre over which the crotch seam goes from Hips to the legs
LOOSE = ((0.95, 0.004), (0.55, 0.016), (0.10, 0.016))   # extra room over the skin by height (z, m): VRoid's slim
# trousers read as leggings; slacks hang straight from the thigh (photos)


def fix(body, rig, ob):
    """Under the crotch, the other leg's bones off (the inner hem bound to the other ankle: webs walking); then the
    legs loosened along the skin normal on the basis and every key."""
    import numpy as np
    me = ob.data
    names = {g.index: g.name for g in ob.vertex_groups}
    fixed = 0
    for v in me.vertices:
        if v.co.z > CROTCH:
            continue
        other = "Right" if v.co.x > 0 else "Left"
        bad = [g.group for g in v.groups if names[g.group].startswith(other)]
        if bad:
            for gi in bad:
                ob.vertex_groups[names[gi]].remove([v.index])
            tot = sum(g.weight for g in v.groups)
            for g in v.groups:
                g.weight /= max(tot, 1e-9)
            fixed += 1
    # the crotch seam: its centre on Hips, fading to the legs over CENTRE_X (as the closed skirts)
    hips = ob.vertex_groups["Hips"]
    for v in me.vertices:
        if not (CROTCH - 0.12 < v.co.z < CROTCH + 0.06):
            continue
        u = min(1.0, abs(v.co.x) / CENTRE_X)
        legw = 0.0
        for g in v.groups:
            if names[g.group].endswith("UpperLeg"):
                legw += g.weight * (1 - u)
                g.weight *= u
        if legw > 0:
            hips.add([v.index], legw + sum(g.weight for g in v.groups if names[g.group] == "Hips"), "REPLACE")
    kb = me.shape_keys.key_blocks
    P = np.array([v.co for v in kb[0].data])
    zs, ds = zip(*sorted(LOOSE))
    extra = np.interp(P[:, 2], zs, ds)
    N = np.array([v.normal for v in me.vertices])
    for k in kb:
        Q = np.array([v.co for v in k.data]) + N * extra[:, None]
        k.data.foreach_set("co", Q.ravel())
    me.update()
    # VRoid joins the trouser legs with shared faces between the thighs, mostly at the back: deleting them left each
    # leg open in a sawtooth slit (skin seen through it in Unity, author 2026-11-25). Under LEG_SPLIT those faces are
    # shared out instead, each to the leg on its side of the centre, the seam between the two sides is ripped, and every
    # vertex there keeps SPLIT_HALF_GAP off the centre on its own side (basis and every key).
    import bmesh
    kb = me.shape_keys.key_blocks
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())   # vertex positions lag the basis key
    left = np.array([sum(g.weight for g in v.groups if names[g.group].startswith("Left")) -
                     sum(g.weight for g in v.groups if names[g.group].startswith("Right")) for v in me.vertices])
    base = np.array([v.co for v in me.vertices])
    side = np.where(left != 0, np.sign(left), np.sign(base[:, 0] + 1e-9))     # x > 0 is the left leg (see above)
    m = base[:, 2] < LEG_SPLIT
    for k in kb:
        Q = np.array([v.co for v in k.data])
        Q[m, 0] = side[m] * np.maximum(side[m] * Q[m, 0], SPLIT_HALF_GAP)
        k.data.foreach_set("co", Q.ravel())
    me.vertices.foreach_set("co", np.array([v.co for v in kb[0].data]).ravel())
    me.update()
    bm = bmesh.new()
    bm.from_mesh(me)
    drop = [f for f in bm.faces if max(v.co.z for v in f.verts) < LEG_SPLIT
            and min(v.co.x for v in f.verts) < 0 < max(v.co.x for v in f.verts)]
    bmesh.ops.delete(bm, geom=drop, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    # what the cut leaves open between the hems' rims and the crotch: the slot of each leg's inner wall, filled
    # over its own rim (existing vertices only: weights and keys come along)
    rim = [e for e in bm.edges if e.is_boundary and all(SPLIT_FILL_FROM < v.co.z < LEG_SPLIT + 0.05 for v in e.verts)]
    new = bmesh.ops.holes_fill(bm, edges=rim, sides=0)["faces"]
    shut = len(bmesh.ops.triangulate(bm, faces=new, quad_method="BEAUTY", ngon_method="BEAUTY")["faces"])
    # scraps of the hems' join left floating between the ankles (15-16 faces each, x 1-2 cm off the centre)
    seen, scraps = set(), []
    for f0 in bm.faces:
        if f0 in seen:
            continue
        stack, isl = [f0], []
        seen.add(f0)
        while stack:
            f = stack.pop()
            isl.append(f)
            for e in f.edges:
                for g in e.link_faces:
                    if g not in seen:
                        seen.add(g)
                        stack.append(g)
        if len(isl) < SCRAP_FACES and max(v.co.z for f in isl for v in f.verts) < SPLIT_FILL_FROM:
            scraps += isl
    bmesh.ops.delete(bm, geom=scraps, context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    if SHORT:       # shorts: a clean cut, keys and weights ride along in bmesh
        bmesh.ops.bisect_plane(bm, geom=list(bm.verts) + list(bm.edges) + list(bm.faces), plane_co=(0, 0, SHORT),
                               plane_no=(0, 0, 1), clear_inner=True)
    bmesh.ops.recalc_face_normals(bm, faces=list(bm.faces))
    left_open = sum(1 for e in bm.edges if e.is_boundary and all(SPLIT_FILL_FROM < v.co.z < LEG_SPLIT + 0.05 for v in e.verts))
    print("pantalon: %d caras cierran el lado de adentro de las piernas; bordes abiertos que quedan: %d; %d caras sueltas fuera" % (shut, left_open, len(scraps)))
    bm.to_mesh(me)
    bm.free()
    me.update()
    print("pantalon: %d vertices con la otra pierna quitada, %d caras entre piernas fuera, holgura %.0f-%.0f mm" % (
        fixed, len(drop), 1000 * min(ds), 1000 * max(ds)))


tb.POST = fix


def sheet(body, rig, ob):
    body.hide_render = False
    pp.review_light()
    os.makedirs(TILES, exist_ok=True)
    tiles = []
    for i, (lab, rz, fn) in enumerate((("frente", 0, pg.pose_arms_down), ("tres cuartos", -35, pg.pose_arms_down),
                                       ("perfil", -90, pg.pose_arms_down), ("espalda", 180, pg.pose_arms_down),
                                       ("paso", -70, al.pose_walk), ("guardia", -35, fb.pose_guard),
                                       ("sentado", -45, fl.pose_sit), ("sentado", 0, fl.pose_sit))):
        fb.set_pose(rig, fn)
        tiles.append(ap.tile(rig, rz, lab, os.path.join(TILES, "t%d.png" % i), 0.62 * H, 1.30 * H))
    pg.stitch([tiles[:4], tiles[4:]], SHEET)
    pg.reset_pose(rig)


def main(args):
    sys.stdout.reconfigure(line_buffering=True)
    body, rig = pg.open_sex(tb.SEX)
    ob = tb.build(body, rig, ST)
    fix(body, rig, ob)
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, tb.NAME + ".blend"))
    fixed = [True] * len(ob.data.vertices)
    for lab, fn in (("de pie", pg.pose_arms_down), ("paso", al.pose_walk), ("guardia", fb.pose_guard),
                    ("sentado", fl.pose_sit)):
        fb.set_pose(rig, fn)
        print("MEDIDA %-8s pantalon dentro del cuerpo: %d (max %.1f mm)" % (lab, *tb.inside(body, ob, fixed)))
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, ob)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
