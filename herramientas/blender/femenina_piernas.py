"""Heavy armour leg pieces for the female VRoid body (humano_f, 1.70 m), fan-service cut: a black
cloth brief with a high-cut leg line (pantalon_f, the trouser slot), a belly plate that continues the
breastplate down to the crotch along that line with an oval hip plate on each side (faldar_f),
thigh-high plate boots: knee cop with a thigh wrap up to mid-thigh and a mail ring behind the knee (rodilleras_f) and tall greaves
with boot and sabaton (grebas_f). Bare skin between the boot tops and the brief.

    blender --background --factory-startup --python femenina_piernas.py [-- nokeys nosheet export]

Built on armadura_piernas without editing it (knee, greave, boot, covers, poke). Copied here
only what hard-codes male heights (hip_cover, peto_edge, pose_sit); the brief is new (al.pants cut by a
curved leg line). Refs femenina_21 (thigh-high boots) and femenina_22 (high-cut plate body).
Needs salida/Armaduras/peto_placas_f.blend (femenina_peto.py).
Out: salida/Armaduras/piernas_f.blend, {pantalon,faldar,rodilleras,grebas}_f.blend/.fbx with
`export`, docs/galeria/personajes/femenina_piernas.png.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Quaternion, Vector, noise  # noqa: E402
import copy  # noqa: E402
import json  # noqa: E402

import armadura_brazos as ab  # noqa: E402  (Cover, tree, blur, finish, cloth_mat, outlines)
import armadura_pesada as ap  # noqa: E402  (OUT, tile, export, verify, pose_lunge)
import armadura_peto_mcp as pm  # noqa: E402  (ROLL, sharpen)
import armadura_peto_placas as pp  # noqa: E402  (harden, world_uv, roll)
import armadura_piernas as al  # noqa: E402  (knee, greave, boot, covers, poses, poke)
import femenina_peto as fp  # noqa: E402  (copy_keys with the female keys, smoothed; K)
import gotica_brazos as gb  # noqa: E402  (cgrid, columns)
import gotica_piernas as gk  # noqa: E402  (knee: cop + lames, cop_geom, room, frames, _ph)
import personajes_galeria as pg  # noqa: E402

K = fp.K                    # female height over male: male z values scale by this
PETO_BLEND = os.path.join(ap.OUT, fp.NAME + ".blend")
SUFFIX = "_f"
SHEET = os.path.join(pg.GAL, "femenina_piernas.png")

# ------------------------------------------------------------------ styles
PANTALON = dict(al.PANTALON,
                ease=0.0015, over=0.0,      # brief: skin tight; no shirt under the female peto yet
                waist=0.99,                 # just above the peto bottom (0.970): tucks under it
                folds=0.0006, knee=0.0)     # faint wrinkles
# High-cut leg line of the brief (leotard), as a height over the hip by |x|: BASE over the crotch
# gusset (|x| < X[0]; crotch at 0.866), rising to BASE + RISE at the hip bone (|x| = X[1]). In front the
# rise is steep (smooth(u) ** P_FRONT: ~0.92 over the thigh); behind it stays low across the buttocks
# (** P_BACK: ~0.875). Front and back blend over BLEND m in y around the thigh centre. (An angle around
# the thigh centre left the crotch bare in front: painted underwear showed.)
LEG_C = (0.083, 0.03)       # thigh centre (x, y) at the hip: UpperLeg head
# Front: straight diagonals (linear in |x|) from the gusset to ~1.005 at the hip, a sleek leotard V
# (with a smooth rise to 0.955 it read as a diaper); back: smooth(u) ** P_BACK, low over the buttocks.
CUT = dict(base=0.855, rise=0.15, x=(0.025, 0.14), p_back=2.0, blend=0.08)
PLATE = dict(
    ease=0.004, thick=0.006,
    tuck=0.022,             # top reaches this far up under the breastplate
    margin=0.006,           # bottom edge this far above the brief's edge: a thin black border shows
    side=62,                # torso angle (deg) where the plate ends: there the leg line meets the peto
    min_h=0.008,            # at least this tall where the leg line nears the peto (no sliver)
    # weights: the body's own at the nearest skin (SKIN_BONES, normalized), so the plate bends with the
    # skin like the brief: rigid on Hips 507 verts sat in the belly sitting, thigh_follow only 380.
    hips_top=0.0,           # blend toward Hips in the plate's upper half (0 = off; for a crotch crease)
)
SKIN_BONES = ("Hips", "Spine", "LeftUpperLeg")   # left half; ab.finish renames Left -> Right on the mirror
if "Spine" not in ab.GROUPS:
    ab.GROUPS = ab.GROUPS + ("Spine",)   # ab.obj/weigh index this tuple
# Hip plate (ref femenina_22): one oval shell per side on the pelvis ABOVE the hip joint (UpperLeg head
# z 0.919), so the thigh turns below it. al.tassets hung below the joint: rigid on the thigh they swung
# off as a shell sitting, on the skin's weights they sank into the hip (508 sitting).
HIP = dict(
    t=90, half=28,          # torso angle (deg) of the centre and half width: ~0.15 m along the hip (22 hid behind the arm)
    low=0.92,               # lowest point of the round bottom (centre)
    tuck=-0.002,            # top just under the peto's rolled bottom edge: a real tuck (0.02) went through the
                            # peto, which is skin tight at the hip side (158 verts inside it)
    dome=0.020,             # convex outward at the middle, 0 at every edge: it rests on the hip all round
    ease=0.004, thick=0.006,
)
BOOT_TOP = 0.71             # thigh-high boot top z at the front (mid-thigh 0.73, crotch 0.866)
BOOT_TOPS = dict(muslo=BOOT_TOP, rodilla=0.635)   # kit seed: thigh-high or knee-high (a short collar over the knee cup)

# ------------------------------------------------------------------ kit archetypes (2026-11-22)
# Plate belt on the hip bone (crop top and skirt kits, no belly plate): a narrow band all round over the
# brief, a little lower at the front; the hip plates or the plate skirt hang from it, tucked under its
# bottom edge. ease leaves room for the skirt's top lames under it (their base + thick + SEAM < ease).
# Thinner (author 2026-11-23, "sacale grosor al cinto"): thick 5 -> 3 mm, its own rolled rim 5 -> 3 mm (was
# pm.ROLL), buckle dome 6 -> 4 mm; ease stays 9 mm here (plates tuck under), BELT_CLOTH_EASE when only cloth does.
BELT = dict(z=0.975, h=0.034, dip=0.012, ease=0.009, thick=0.003, roll=(0.003, 0.003),
            plate=None)     # front plate (seed): (half width rad, extra below, extra above, dome) or None
BELT_PLATE = (0.30, 0.016, 0.008, 0.004)
# Measured on falda_larga_v3 (median off the skin standing / belt front in the hip crease, knees to chest):
# 9 mm 15.4 / 19.0 (and 5 mm plates); 5 mm 10.0 / 11.5 and 6 mm 10.8 / 11.7, but the skirt top crosses the belt
# already at rest (16 faces; 429 / 191 with the thigh at 45 deg); 7 mm 11.7 / 17.0, 0 at rest, 60 at 45 deg.
BELT_CLOTH_EASE = 0.007     # belt off the brief when no plate tucks under it (cloth skirt kits): 9 -> 7 mm
# hip plates under the belt: ~5 cm tall (the belt sits lower than the peto edge), wider toward the back:
# the brief is cut away at the sides and the VRoid painted panties (top ~0.975 all round, lower at the
# sides) showed white between the brief and plates at 62-118 deg. Centre 100, half 38 and the 2 cm dome
# read bulky from the back (author, 2026-11-22; 12 mm median off the skin, 21 at p90): now 62-124 deg
# and a flat 8 mm dome.
HIP_BELT = dict(HIP, t=93, half=31, low=0.905, dome=0.008)
CROTCH = 0.866              # z of the crotch (book 3, female)
# Plate skirt (falda de placas): rows (tiers) of narrow steel lames all round, each tier tucked under the
# one above (flare > thick + SEAM, book 4.4), the top tier under the belt or the breastplate. Each lame is
# rigid (constant weights) and follows ITS thigh (a lame never crosses x = 0), like the cloth faldon halves:
# the thigh share grows down the tiers and toward the front.
SKIRT = dict(
    rows=3, drop=0.11,          # tiers; bottom this far below the crotch
    lames=7, gap=1.2,           # lames per half (front to back), gap between lames (deg)
    slit="none", slit_w=14,     # none / front / sides: lames whose centre is within slit_w deg are left out below the top tier
    ease=0.0015, thick=0.004, flare=0.010, overlap=0.014, tuck=0.012,
    tip=0.010,                  # round drop of each lame's bottom on the last tier
    bell=0.12,                  # A-line: every point stands this much further out per metre below the anchor
    # LeftUpperLeg share per tier, top to bottom (rest Hips), front and back (blended by (1 + cos t) / 2);
    # None = the body's skin weights (capped at top_cap).
    # Measured (seed 3): with (0.5, 0.75, 0.9) front / (0.15, 0.3, 0.45) back, walking, the thigh went 1.5 cm
    # through the front lames and the back thigh 3 cm through the back ones (1068 verts); sitting 5 cm (1344).
    # A rigid top tier cannot work: on Hips the seated thigh goes 5 cm through it, on the thigh it rotates
    # about the hip joint and its top rises 6 cm out of the belt walking (8.6 sitting). So the top tier
    # bends with the groin on the skin's weights (as the base belly plate and the kit's top tasset lame,
    # book 13), the tiers below are rigid on the thigh.
    # Sitting (2026-11-22): with (None, 1, 1) front / (None, 0.7, 1) back each tier turned its own amount
    # (top tier ~0, then ~76, then 90 deg): seated, the side and back lames fanned out round the hip like a
    # tutu and the top tier's front lames, bent by the groin weights, stood up (pointing up). Now the tiers
    # below the top one share ONE amount per lame (they turn together and slide over each other): 1.0 at
    # the front (on the lap), 0.35 at the back (they swing under the seat instead of out), ~0.67 at the side
    # (down along the thigh); the top tier's thigh share is capped (0.6: none stands up).
    shares={2: ((None, 1.0), (None, 0.35)), 3: ((None, 1.0, 1.0), (None, 0.35, 0.35))},
    top_cap=0.6,                # thigh share cap of the top tier's skin weights (see capped)
    hang_z=0.93,                # below this the skirt's hull never narrows going down (the hip cover's taper
                                # pulled the front lames in between the thighs: it read as shorts)
)
SKIRT_DROP = (0.08, 0.15)   # seed range of the hem below the crotch
SKIRT_MAX_DROP = SKIRT_DROP[1]
# Knee (2026-11-23, second round): articulated like the approved gothic knee (gotica_piernas.knee: cop 50/50 centred on
# the knee point + one lame above, 100 % thigh, and 1-2 below, 100 % shin, sliding under it, book 4.4), plain (no
# flutes, points or cusps) and at bare-leg clearance. The kit's single cup (first round) rode up onto the thigh like a
# cap at 90 deg with the mail bulging under it, and its bottom rim stood out like a visor (D28).
RODILLERA = dict(gk.RODILLERA,
                 ease=0.004, thick=0.005,      # bare leg (the gothic 0.008 / 0.006 sit over trousers)
                 # cop wider round the outer side (and a little inner): at 90 deg the side of the knee was all mail
                 cop=(25, 0.005, 85, 0.045 * K),   # -60..110 deg (round 4; 130 behind the knee axis fanned out walking and
                                               # stood off like a hood seated; the inner side of a bent knee was all mail with -44)
                 point=(0.0, 0.0), dome=0.010, flutes=(0, 0.0, 0.0045), cusp=0.0,
                 lame_h=0.030 * K, lames_up=1, lames_down=2,
                 tuck=0.024, overlap=0.014,    # deep tucks: bent, the cop slid 4 cm off a 1.2-1.6 cm tuck (black slot)
                 # scales, not fins: each lame one layer (lame thick + SEAM) under the plate above it, flat (no campana:
                 # with it the stack splayed like claws bent, D28); the cop on top
                 lame_thick=0.0035, flare=0.0015,
                 # round 4 (author: «se ven la separación de las cosas de acero», seated): only the cop turns half the
                 # knee (and the Knee_L/R key keeps it rigid, KNEE_KEY); the top lame rides the thigh and the lower lames
                 # the shin. Graded shares (0.25/0.5/0.75) opened 9-16 deg slots seated and the linear blend pulled the
                 # plates 21-29 % toward the joint, under the lame they should cover (the mail showed through)
                 shares=dict(up=0.0, cop=0.5, down=(1.0, 1.0)),
                 turn=50,                      # deg the cop turns against its lames seated (45) + margin: the top lame
                                               # and the first lower one reach this far under it, round the knee axis
                 # seiza (knee 157-160, 2026-11-26): the cop turns 80 against its lames; reaching that far at rest they
                 # would show below the cop's other edge. So the Knee_ keys also slide the top lame and the first lower
                 # one further under the cop: built again reaching deep_turn, the difference goes into the key, full at
                 # KNEE_KEY['deep'] (knee_keys extra)
                 deep_turn=(85, 70),           # (top lame, first lower one): measured on the seiza slice; more on the
                                               # lower one runs it out past the cop's bottom edge
                 deep_axis_min=0.003,          # and on the sides too (axis_min left a mail wedge on the inner side)
                 axis_min=0.012,               # m from the bending axis: nearer (the sides) the plates barely slide
                 seam=0.0015,                  # air between stacked lames (book 4.4 SEAM is 3.5 mm): four layers
                                               # (lower lames, top lame, cop) at 5 mm steps keep the cop at 0.019
                 ridge=0.0,                    # cuisse keel (variants: 0 / 0.006 / 0.009)
                 # thigh wrap (cuisse): front, outer and inner, the back open; ends rounded and rimmed, not strips
                 cuisse=(-100, 110),           # (-125, 125) left two thin strips standing off the back of the thigh; 125 a board
                 top_tuck=0.014,               # top edge this far over the boot-top line
                 inner_drop=0.025,             # the top dips on the inner side...
                 outer_rise=0.030,             # ...and sweeps up on the outer side (a straight cut read as a tube)
                 end_round=18, end_rise=0.015, end_drop=0.05,   # ends: the top comes down 5 cm, a rounded tail, not a board (round 4)
                  # 0.035 (and 2 cm past the lames) left a mail triangle at the side bent
                 end_hug=0.0015,               # the ends' inner face this far off the bare skin (round 4)
                 past_rise=0.005)  # last deg of each end: the bottom rises this much (rounded corner)
GREBA = dict(al.GREBA, back=-0.115 * K, bottom=(-0.478 * K, 0.018 * K),
             tuck=-0.004, fall=40,          # top just below the last knee lame's rolled lower edge: both are rigid on the shin,
                                            # nothing slides (tucked under it the greave went 3.6 mm into the shin, laid over
                                            # it the rims crossed in 860 faces), then down to the back
             escarpe=dict(al.ESCARPE, toe='pointed', nose=0.025))   # pointed toe cap (refs femenina_21, 23)
KNEE = dict(
    band=0.03,              # the greave's top flares over this much next to its edge...
    back_flare=0.006,       # ...out this far round the back: its rim lip came within 1 mm of the skin at the top of the
)                           # calf (the cover hugs the knee pit), no room for the mail
# Mail behind the knee (author 2026-11-23, DECISIONES): a ring round each knee from the leg skin, as the
# stockings, with the skin's weights so it bends with the knee as mail does; under the plates, seen in the
# corva and at the sides. Part of rodilleras_f (material malla).
MAIL = dict(
    lo=0.42, hi=0.62,       # z of the cuts (rest): bottom 2 cm inside the greave's back, top under the thigh wrap
    back_drop=0.035,        # behind, between the thigh wrap's ends, the top dips this much (an arc from end to end,
                            # not a horizontal bandage line); starts past the wrap's ends
    ease=0.004,             # over the stockings (0.001 + 0.0012 thick + folds): at 0.003 they z-fought at the back
    ease_in=0.0035,         # down inside the greave (still over the stockings, 2.2 mm: at 0 they came through it in
    tuck=0.05,              # 2.400 faces); fades to it over the lowest tuck m. The greave's back flare and gap make the room
    thick=0.0012,
    shin_reach=0.03,        # mail with the greave this close above it along its normal is rigid on the shin
    shin_band=0.02,         # and within this of the greave it fades to the shin (1 at the plate, skin weights at 2 cm)
    gap=0.0015,             # least room left under any plate of the knee or greave (nearest surface): 1180 faces of the
                            # greave's top and rim lip crossed the mail with the ease alone
    gap_greave=0.007,       # under the greave's rolled top rim (round 4: 376-416 faces of rim lip still crossed it at 1.5 mm)
    floor=0.0028,           # but never under this (the stockings, 2.2 mm, came through it in 2.300 faces), save inside the
                            # greave: there it goes as low as the greave needs (840 faces crossed the greave with the floor)
    hem=(0.0012, 0.003),    # rolled lip on both edges
)
MAIL_MAT = dict(col=(0.24, 0.25, 0.27), metal=1.0, rep=8.0, nor=1.0, emit=0.0)   # Unity ArmourImport "malla": rep, nor
MAIL_RINGS = (12, 512, 0.25)    # rings across a tile, tile size (px), tilt (wire radii; 0.6 read as wavy columns,
                                # 0 as flowers): 8 tiles per metre -> ~10 mm rings
RARITY = "Comun"            # rodilleras_f (cup, thigh wrap and mail): project rule, every item has its rarity
BOTA = dict(al.BOTA, top=0.18 * K)
SIT_DROP = 0.40 * K         # hips down to knee height when sitting
FULL = (0.80, 1.80)         # sheet frame for the whole 1.70 m body: pivot z, ortho
FOOT = (0.11, 0.34)         # foot close-up: pivot z, ortho

# ------------------------------------------------------------------ thick heel (refs femenina_21, 23)
# Heel pose: Foot turned toes-down HEEL_DEG about its local -X (rest bones are identity: = world X, the
# character's left), Toes turned back the same so the ball and toes lie flat, hips raised by the lift
# measured in heel_lift() so the boot's ball touches z 0. The boot shell (skin weights) and the sabaton
# (rigid Foot / Toes) are built at rest and bend into it; the block heel is built IN the pose and taken
# back to rest through its bone (ab.unpose), so the FBX is in rest pose and needs the pose in Unity.
HEEL_DEG = 28               # plantar flexion (coordinator: 25-30)
HEEL = dict(
    top=(0.023, 0.030),     # half sizes (x, y) of the heel's top, under the boot heel (flared)
    base=(0.017, 0.020),    # half sizes at the ground: ~0.035 x 0.04
    fwd=0.006,              # the base sits this much forward of the top centre (the back slants)
    lift=0.008,             # height of the steel top-lift (its own sole) at the ground
    back=0.032,             # top centre this far in front of the boot's heel back
    round=4.0,              # superellipse exponent of the section (rounded corners)
    seat=0.0015,            # the top sinks this far into the boot's 2 mm sole (no seam can open; stays inside the leather)
)
# The shoe under the block is rigid on the foot (book 6): skin weights gave the heel cup and sole some LowerLeg, so they
# moved against the 100 % Foot block when the ankle bent. Below SHOE_RIGID_Z (rest) every LowerLeg weight goes to Foot,
# fading back to the skin weights by SHOE_BLEND_Z; the shaft above keeps them and stays inside the shin's greave.
SHOE_RIGID_Z = 0.05
SHOE_BLEND_Z = 0.08
SHOE_MIN_LL = 0.02          # a LowerLeg weight under this goes to Foot too: 94 leather verts just over SHOE_RIGID_Z kept
                            # 0.0001-0.02 and drifted ~2 mm off the 100 % Foot block in Unity's duel
TACON_JSON = os.path.join(ap.OUT, "tacon_f.json")
LIFT = [0.0]                # hip lift (m), measured once by heel_lift()

al.PANTALON = PANTALON      # al.frames pads the leg covers by the cloth thickness: use the brief's


def leg_line(x, y):
    u = min(1.0, max(0.0, (abs(x) - CUT["x"][0]) / (CUT["x"][1] - CUT["x"][0])))
    wf = al.smooth(0.5 + (LEG_C[1] - y) / CUT["blend"])
    return CUT["base"] + CUT["rise"] * (wf * u + (1 - wf) * al.smooth(u) ** CUT["p_back"])


# ------------------------------------------------------------------ brief (al.pants, high cut)

def brief(body, rig, st, name, keys):
    """al.pants cut straight at the waist and along the curved leg line: z is swapped for
    z - leg_line in a bisect at 0 (the true z rides along in a float layer and is put back), so the
    edge is one smooth curve, not face teeth. Female body keys."""
    me = body.data.copy()
    ob = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[n] for n in al.LEG_SKIN + ("Spine",) if n in gi}
    skin = ab.skin_slot(me)
    ok = [sum(g.weight for g in v.groups if g.group in want) > 0.5 for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, st["waist"]), plane_no=(0, 0, -1), clear_inner=True)
    oz = bm.verts.layers.float.new("oz")
    for v in bm.verts:
        v[oz] = v.co.z
        v.co.z -= leg_line(v.co.x, v.co.y)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6,
                           plane_co=(0, 0, 0), plane_no=(0, 0, 1), clear_inner=True)
    for v in bm.verts:
        v.co.z = v[oz]
    bm.verts.layers.float.remove(oz)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    assert all(v.co.z > CUT["base"] - 0.01 for v in bm.verts), "leg cut: z not restored"
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        x, y, z = abs(v.co.x), v.co.y, v.co.z
        n = noise.noise(Vector((x * 12, y * 12, z * 55)))
        v.co += v.normal * (st["ease"] + st["folds"] * n)
    for f in bm.faces:
        f.material_index = 0
    roll = pm.ROLL
    pm.ROLL = st["hem"]
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    pm.ROLL = roll
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    for n in ("tela", "tela_borde"):
        me.materials.append(ab.cloth_mat(n))
    pp.harden(ob, st["thick"])
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:
        ob.vertex_groups.remove(g)
    pm.sharpen(ob)
    pp.world_uv(ob)
    ob.parent = rig
    ob.modifiers.new("Armature", "ARMATURE").object = rig
    if keys:
        fp.copy_keys(ob, body, rig)
    print("%s: %d verts, %d tris" % (name, len(me.vertices), sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


def hip_cover(objs, zr=(0.86 * K, 1.14 * K)):
    """al.hip_cover over the female hip heights."""
    c = Vector((al.AXIS[0], al.AXIS[1], 0.0))
    ts = np.radians(np.arange(-180, 180, 3))
    zs = np.arange(zr[0], zr[1] + 1e-9, 0.005)
    C = ab.Cover(lambda t, z: c + Vector((0, 0, z)), lambda t, z: Vector((math.sin(t), -math.cos(t), 0.0)),
                 ts, zs, [(al.Inward(ab.tree(o), 0.4), 0.4) for o in objs], wrap_t=True)
    taper = al.HANG_TAPER * (zs[1] - zs[0])
    for i in range(len(zs) - 2, -1, -1):
        C.R[i] = np.maximum(C.R[i], C.R[i + 1] - taper)
    return C


def peto_edge(peto, C):
    """al.peto_edge starting below the female peto bottom (0.970; the male search began at 0.98)."""
    bvh, L = ab.tree(peto), 0.4
    ts = np.radians(np.arange(-180, 180, 3))
    bot, rin = [], []
    for t in ts:
        d = Vector((math.sin(t), -math.cos(t), 0.0))
        z = 0.98 * K
        while z < 1.2 * K and bvh.ray_cast(C.origin(t, z) + d * L, -d, L)[0] is None:
            z += 0.002
        bot.append(z)
        hit = bvh.ray_cast(C.origin(t, z + 0.012) + d * L, -d, L)
        rin.append(L - hit[3] - al.PETO_T if hit[0] is not None else C.r(t, z) + 0.02)
    bot = ab.blur(np.array([bot]), 2, 1, True)[0]
    per = 2 * math.pi
    return (lambda t: float(np.interp(t, ts, bot, period=per)),
            lambda t: float(np.interp(t, ts, rin, period=per)))


def skin_weights(body, bones):
    """f(co) -> the body's weights on bones at the nearest skin face (inverse-distance over its verts),
    normalized: the transfer the cloth gets by copying the skin."""
    from mathutils.bvhtree import BVHTree
    me = body.data
    gi = [body.vertex_groups[b].index for b in bones]
    W = [[sum(g.weight for g in v.groups if g.group == i) for i in gi] for v in me.vertices]
    polys = [tuple(p.vertices) for p in me.polygons]
    bvh = BVHTree.FromPolygons([v.co for v in me.vertices], polys)

    def f(co):
        loc, _, i, _ = bvh.find_nearest(co)
        vs = polys[i]
        k = [1 / ((me.vertices[j].co - loc).length + 1e-4) for j in vs]
        w = [sum(W[j][b] * x for j, x in zip(vs, k)) / sum(k) for b in range(len(bones))]
        t = sum(w)
        return {b: x / t for b, x in zip(bones, w) if x / t > 0.01} if t > 1e-6 else {"Hips": 1.0}
    return f


def hip_plate(C, edge, st, mats):
    """Left oval hip shell on the hull: straight top tucked under the peto, round bottom (half ellipse)
    down to st['low'], domed st['dome'] at the middle, rolled rim except the tucked top, one rivet.
    100 % Hips."""
    bot, rin = edge
    e, th = st["ease"], st["thick"]
    tc, hw = st["t"] * al.D2R, st["half"] * al.D2R
    hi = lambda t: bot(t) + st["tuck"]  # noqa: E731
    lo = lambda t: hi(t) - (hi(t) - st["low"]) * math.sqrt(max(0.0, 1 - ((t - tc) / hw) ** 2))  # noqa: E731

    def base(t):            # under the peto's inner face at the tuck
        zt = bot(t) + 0.5 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, zt) - th - ab.SEAM))

    def push(t, z, v):      # dome 0 at the bottom edge and from the peto's edge up (the tuck stays flat)
        u = (t - tc) / hw
        q = min(1.0, max(0.0, (z - lo(t)) / max(1e-4, bot(t) - lo(t))))
        return base(t) + st["dome"] * (1 - u * u) * 4 * q * (1 - q)
    w = hw * 0.97           # short flat ends, not points (as the knee cup)
    bm, rows = ab.grid(C, tc - w, tc + w, 32, lo, hi, 12, push)
    pp.outward(bm, C.origin(tc, st["low"]))
    ab.rim(bm, rows["hi"])
    out = [ab.obj(bm, "cadera", mats, {"Hips": 1.0})]
    ab.harden(out[0], th)
    bm = bmesh.new()
    z = hi(tc) - st["tuck"] - 0.012
    ab.rivet(bm, C.point(tc, z, push(tc, z, 0) + th), C.direction(tc, z), {"Hips": 1.0})
    out.append(ab.obj(bm, "cadera_remache", mats))
    return out


def belly_plate(C, edge, st, mats, skin):
    """Left half of the plate from under the breastplate down to the crotch, its bottom edge on the
    brief's leg line + margin (found on the hull by a few fixed-point steps). Skin weights."""
    bot, rin = edge
    e, th = st["ease"], st["thick"]
    hi = lambda t: bot(t) + st["tuck"]  # noqa: E731

    def lo(t):
        z = 0.9
        for _ in range(6):
            p = C.point(t, z, e)
            z = leg_line(p.x, p.y) + st["margin"]
        return min(z, hi(t) - st["tuck"] - st["min_h"])

    def push(t, z, v):      # under the breastplate's inner face at the tuck
        zt = bot(t) + 0.6 * st["tuck"]
        return max(0.0015, min(e, rin(t) - C.r(t, zt) - th - ab.SEAM))
    bm, rows = ab.grid(C, 0.0, st["side"] * al.D2R, al.NG["fauld"], lo, hi, 16, push)
    pp.outward(bm, C.origin(0, 0.92))
    ab.rim(bm, rows["hi"] | al.seam(bm))
    zm = (lo(0.0) + hi(0.0)) / 2

    def wts(co):            # the skin's weights; optionally toward Hips over the upper half
        w = skin(co)
        k = st["hips_top"] * al.smooth((co.z - zm) / 0.03)
        if k <= 0:
            return w
        w = {b: x * (1 - k) for b, x in w.items()}
        w["Hips"] = w.get("Hips", 0.0) + k
        return w
    ob = ab.obj(bm, "vientre", mats, wts)
    ab.harden(ob, th)
    print("belly plate: bottom z %.3f (centre) .. %.3f (side)" % (lo(0.0), lo(st["side"] * al.D2R)))
    return [ob]


def belt(C, st, mats):
    """Left half of the plate belt (100 % Hips), optional front plate over it."""
    lo = lambda t: st["z"] - st["h"] / 2 - st["dip"] * max(0.0, math.cos(t)) ** 2  # noqa: E731
    hi = lambda t: lo(t) + st["h"]  # noqa: E731
    roll, pm.ROLL = pm.ROLL, st["roll"]
    try:
        bm, rows = ab.grid(C, 0.0, math.pi, 72, lo, hi, 4, lambda t, z, v: st["ease"])
        pp.outward(bm, C.origin(math.pi / 2, st["z"]))
        ab.rim(bm, rows["ends"])
        out = [ab.obj(bm, "cinturon", mats, {"Hips": 1.0})]
        ab.harden(out[0], st["thick"])
        if st["plate"]:
            out.append(belt_plate(C, st, lo, hi, mats))
    finally:
        pm.ROLL = roll
    return out


def belt_plate(C, st, lo, hi, mats):
    """The buckle plate over the belt's front, clearing its rolled rim."""
    tw, below, above, dome = st["plate"]
    base = st["ease"] + st["thick"] + ab.SEAM + st["roll"][0]
    bm, rows = ab.grid(C, 0.0, tw, 12, lambda t: lo(t) - below * math.cos(0.5 * math.pi * t / tw) ** 0.5,
                       lambda t: hi(t) + above, 6,
                       lambda t, z, v: base + dome * (1 - (t / tw) ** 2) * math.sin(math.pi * v))
    pp.outward(bm, C.origin(0.0, st["z"]))
    ab.rim(bm, al.seam(bm))
    ob = ab.obj(bm, "cinturon_placa", mats, {"Hips": 1.0})
    ab.harden(ob, st["thick"])
    return ob


def capped(skin, cap):
    """skin() with the thigh share held under cap (the rest to Hips)."""
    def f(co):
        w = dict(skin(co))
        s = w.get("LeftUpperLeg", 0.0)
        if s > cap:
            w["LeftUpperLeg"] = cap
            w["Hips"] = w.get("Hips", 0.0) + s - cap
        return w
    return f


def plate_skirt(C, edge, st, mats, skin):
    """Left half of the plate skirt hanging from edge (bot, rin: the belt's or the breastplate's bottom);
    skin: skin_weights() for the top tier."""
    bot, rin = edge
    C = copy.copy(C)        # own hull: hangs straight down below hang_z (see SKIRT)
    C.R = C.R.copy()
    for i in range(len(C.zs) - 2, -1, -1):
        if C.zs[i] < st["hang_z"]:
            C.R[i] = np.maximum(C.R[i], C.R[i + 1])
    n, nl, th, f, ov = st["rows"], st["lames"], st["thick"], st["flare"], st["overlap"]
    bell = lambda t, z: st["bell"] * max(0.0, bot(t) - z)  # noqa: E731
    zb = CROTCH - st["drop"]
    gap = st["gap"] * al.D2R
    w = (math.pi - nl * gap) / nl
    top = lambda t: bot(t) + st["tuck"]  # noqa: E731
    h = lambda t: (top(t) - zb + (n - 1) * ov) / n  # noqa: E731

    def base(t):            # under the anchor's inner face at the tuck; every tier the same (flare clears)
        zt = bot(t) + 0.5 * st["tuck"]
        return max(st["ease"], min(0.006, rin(t) - C.r(t, zt) - th - ab.SEAM))
    out, rivets = [], bmesh.new()
    for i in range(nl):
        t0 = gap / 2 + i * (w + gap)
        t1, tc = t0 + w, t0 + w / 2
        slit = (st["slit"] == "front" and tc < st["slit_w"] * al.D2R) or \
               (st["slit"] == "sides" and abs(tc - math.pi / 2) < st["slit_w"] * al.D2R)
        fw = (1 + math.cos(tc)) / 2
        for k in range(n):
            if slit and k > 0:
                continue
            hi = (lambda k: lambda t: top(t) - k * (h(t) - ov))(k)
            tip = st["tip"] if k == n - 1 else 0.0
            lo = (lambda hi, tip: lambda t: hi(t) - h(t) - tip * al.edge_shape("round", (t - tc) / (w / 2)))(hi, tip)
            bm, rows = ab.grid(C, t0, t1, 8, lo, hi, 6, lambda t, z, v: base(t) + f * (1 - v) + bell(t, z))
            pp.outward(bm, C.origin(tc, hi(tc)))
            ab.rim(bm, rows["hi"])
            sf, sb = st["shares"][n]
            if sf[k] is None and st.get("top_cap") is not None:
                wts = capped(skin, st["top_cap"])
            elif sf[k] is None:
                wts = skin
            else:
                s = sf[k] * fw + sb[k] * (1 - fw)
                wts = {"Hips": 1 - s, "LeftUpperLeg": s}
            ob = ab.obj(bm, "falda%d_%d" % (k, i), mats, wts)
            ab.harden(ob, th)
            ob.data.attributes.new("lame", "INT", "POINT").data.foreach_set(
                "value", [k * 100 + i + 1] * len(ob.data.vertices))   # sit_keys: tier and lame (rivets 0)
            out.append(ob)
            if k == 0:      # one rivet under the anchor: the lame hangs from it
                z = bot(tc) - 0.009
                v = (z - lo(tc)) / (hi(tc) - lo(tc))
                loc = C.point(tc, z, base(tc) + f * (1 - v) + bell(tc, z) + th)
                ab.rivet(rivets, loc, C.direction(tc, z), wts(loc) if callable(wts) else wts)
    out.append(ab.obj(rivets, "falda_remaches", mats))
    return out


# ------------------------------------------------------------------ knee (bare leg): cup, thigh wrap, greave, mail

def knee(T, Kc, s_top, st, mats, deep=False):
    """Articulated knee on gotica_piernas.cop_geom (plain): cop over one lame above and two below that lie as scales,
    each one layer under the plate above it (book 4.4 by offset, not campana), with LowerLeg shares stepping a
    quarter each so neighbours overlap at 0-110 deg; then the boot's thigh wrap under the top lame (cuisse())."""
    g = gk.cop_geom(st)
    e, th, lt, f = st["ease"], st["thick"], st["lame_thick"], st["flare"]
    step = lt + st["seam"]
    sh = st["shares"]
    w = lambda x: {"LeftUpperLeg": 1 - x, "LeftLowerLeg": x} if 0 < x < 1 else {  # noqa: E731
        "LeftLowerLeg" if x else "LeftUpperLeg": 1.0}
    xn, sc, h = g["xn"], g["sc"], st["lame_h"]
    nd = len(g["downs"])
    base = e + (nd + 1) * step                          # the cop, over the top lame, over the lower lames
    top, bot = g["top"], g["bot"]
    turn, turn_dn = (math.radians(a) for a in (st["deep_turn"] if deep else (st["turn"],) * 2))

    def reach(t, s_edge, sign, turn):
        """s the lame must reach under the cop edge s_edge so it still covers after the cop turns st['turn'] about
        the knee axis (the cop goes down the thigh's lame, up the shin's); None near the axis (sides, back)."""
        d = (Kc.r(t, 0.0) + base) * math.cos(t)       # off the bending axis (~X through the knee) at its height
        if d < st["deep_axis_min" if deep else "axis_min"]:
            return None
        return d * math.tan(max(-1.3, min(1.3, math.atan2(s_edge, d) - sign * turn)))
    lo0, hi0, ed0 = g["ups"][0]
    hi1, ed1 = g["downs"][0][1], g["downs"][0][2]

    def up_lo(t):           # never past the cop's other edge (it would show below it)
        r = reach(t, top(t), 1, turn)
        return lo0(t) if r is None else min(lo0(t), r if deep else max(r, bot(t) + 0.006))

    def down_hi(t):
        r = reach(t, bot(t), -1, turn_dn)
        return hi1(t) if r is None else max(hi1(t), r if deep else min(r, top(t) - 0.006))
    g["ups"][0] = (up_lo, g["ups"][0][1], ed0)
    g["downs"][0] = (g["downs"][0][0], down_hi, ed1)
    out, rv = [], bmesh.new()
    lcols = gb.columns(g["t0"], g["t1"], 2 * g["span"] / gk.LAME_COLS)

    def lame(lo, hi, base, edge, far_up, name, wt):
        def push(t, s, v):
            d = (s - edge(t)) if far_up else (edge(t) - s)
            return base + f * al.smooth(d / h)
        bm, rows = gb.cgrid(Kc, lcols, lo, hi, gk.LAME_ROWS, push)
        pp.outward(bm, Kc.origin(0, sc))
        ab.rim(bm, (rows["lo"] if far_up else rows["hi"]) | rows["ends"])     # tucked edge and ends: no lip
        ob = ab.obj(bm, name, mats, wt)
        ab.harden(ob, lt)
        for t in (lcols[3], lcols[-4]):
            s_ = hi(t) - 0.4 * h if far_up else lo(t) + 0.4 * h   # on the part that shows
            ab.rivet(rv, Kc.point(t, s_, push(t, s_, 0.5) + lt), Kc.direction(t, s_), wt, r=0.0030)
        return ob
    # the top lame over the first lower one: under the cop they overlap at rest and part as the knee bends
    ups = [lame(lo, hi, e + nd * step, edge, True, "lama_sup%d" % k, w(sh["up"]))
           for k, (lo, hi, edge) in enumerate(g["ups"])]
    out += ups
    for k, (lo, hi, edge) in enumerate(g["downs"]):    # k = 0 under the cop, outermost; the last innermost
        out.append(lame(lo, hi, e + (nd - 1 - k) * step, edge, False, "lama_inf%d" % k, w(sh["down"][k])))

    def cop_push(t, s, v):
        y = 2 * v - 1
        return base + st["dome"] * (1 - xn(t) ** 2) * (1 - y * y)
    bm, rows = gb.cgrid(Kc, gb.columns(g["t0"], g["t1"], 2 * g["span"] / gk.COP_COLS), g["bot"], g["top"], gk.COP_ROWS, cop_push)
    pp.outward(bm, Kc.origin(0, sc))
    ab.rim(bm)
    cop = ab.obj(bm, "copa", mats, w(sh["cop"]))
    ab.harden(cop, th)
    for t in (g["tc"] - 0.80 * g["hwr"], g["tc"] + 0.80 * g["hwr"]):
        ab.rivet(rv, Kc.point(t, sc, cop_push(t, sc, 0.5) + th), Kc.direction(t, sc), w(sh["cop"]), r=0.0040)
    out = [cop] + out
    out.append(cuisse(T, s_top, g, st, mats, ups))
    out.append(ab.obj(rv, "remaches", mats))
    print("knee: lames at %.4f..%.4f, cop at %.4f over the cover; front tucks up %.4f down %.4f" % (
        e, e + nd * step, base, top(0.0) - up_lo(0.0), down_hi(0.0) - bot(0.0)))
    return out


KNEE_KEY = dict(flex=120.0, deep=160.0)  # Knee_L / Knee_R hold this knee flexion (deg); driven by joint_key_value (exact for the 50/50
# cop). 120, not 90 (2026-11-26): Blender caps a key's value at 10 and seiza (157-160) needs 9.6-11.5 of a 90 key; of a
# 120 key 4.0-4.8, up to 6.7 at JOINT_KEY_MAX_FLEX. HeavyArmour.KneeKeyFlex must match the rodilleras_f.fbx in the game.
# deep: the flexion at which the lames' slide under the cop (RODILLERA deep_turn) is full.
# Elbow_L / Elbow_R (coderas_f): the same for the elbow cop, driven the same way. 110: the hug and guard poses
# (measured 109-112 in taiiku-zuwari); the arms bend about -Z (left) / +Z (right) in rest space (forearm forward).
ELBOW_KEY = dict(flex=110.0)
# prefix: (upper bone, lower bone, flexion end bone, KEY dict, rest bending axis per side)
# Past the key's flexion the value goes over 1 (seiza: 4.0 on the knee). Capped here (sec blows up at 180).
JOINT_KEY_MAX_FLEX = 165.0


def joint_key_value(flex, key_flex):
    """Value of a Knee_ / Elbow_ key at this flexion (deg). A 50/50 vertex under linear skinning lands at cos(flex / 2)
    of its distance off the bending axis, turned by flex / 2; the key scales that distance by sec(key / 2) - 1, so
    (sec(flex / 2) - 1) / (sec(key / 2) - 1) puts it back exactly, at any flexion. (The old (1 - cos) rule clamped at
    1 left the cop at 28 % of its radius in seiza: it sank and showed the mail.) Same formula in HeavyArmour."""
    f = math.radians(min(max(flex, 0.0), JOINT_KEY_MAX_FLEX)) / 2
    return (1 / math.cos(f) - 1) / (1 / math.cos(math.radians(key_flex) / 2) - 1)


JOINT_KEYS = {"Knee_": ("UpperLeg", "LowerLeg", "Foot", KNEE_KEY, {"Left": "X", "Right": "X"}),
              "Elbow_": ("UpperArm", "LowerArm", "Hand", ELBOW_KEY, {"Left": (0, 0, -1), "Right": (0, 0, 1)})}


def knee_keys(ob, rig, skip_mat="malla", prefix="Knee_", extra=None):
    """Knee_L / Knee_R (or Elbow_L / Elbow_R, JOINT_KEYS): at KEY['flex'] a vertex shared by the two bones (the cop)
    turns rigidly by its lower share about the joint instead of the linear blend, which pulls it toward the joint
    (to 71 % at 0.5, 90 deg) and under the lames it covers. Offsets solved through the blend (as ab.unpose). The
    mail (skip_mat) bends as skin. extra: rest offsets (n x 3) of the first n vertices at jk['deep'] (the lames sliding
    further under the cop), added to the key of their side scaled to its value there."""
    from mathutils import Matrix as Mx, Vector as Vx
    upper, lower, _, jk, axes = JOINT_KEYS[prefix]
    me = ob.data
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    skip = {i for i, m in enumerate(me.materials) if m and m.name.startswith(skip_mat)}
    bad = {v for p in me.polygons if p.material_index in skip for v in p.vertices}
    gi = {g.name: g.index for g in ob.vertex_groups}
    a = math.radians(jk["flex"])
    one = Mx.Identity(3)
    moved = 0
    for sd in ("Left", "Right"):
        ax = axes[sd] if isinstance(axes[sd], str) else Vx(axes[sd])
        R = Mx.Rotation(a, 3, ax)       # the lower bone's turn against the upper (knee: pose_sit +90 about X)
        key = ob.shape_key_add(name=prefix + sd[0], from_mix=False)
        key.value = 0.0
        key.slider_max = joint_key_value(JOINT_KEY_MAX_FLEX, jk["flex"])   # driven past 1 (joint_key_value)
        u, lw = gi.get(sd + upper), gi.get(sd + lower)
        if u is None or lw is None:
            continue
        k = rig.data.bones[sd + lower].head_local
        for v in me.vertices:
            if v.index in bad:
                continue
            ws = {x.group: x.weight for x in v.groups if x.weight > 0}
            w = ws.get(lw, 0.0)
            if set(ws) != {u, lw} or not 0.02 < w < 0.98:
                continue
            rel = me.shape_keys.reference_key.data[v.index].co - k
            lbs = (1 - w) * rel + w * (R @ rel)
            tgt = Mx.Rotation(w * a, 3, ax) @ rel
            key.data[v.index].co = key.data[v.index].co + ((1 - w) * one + w * R).inverted() @ (tgt - lbs)
            moved += 1
        if extra is not None:
            sc = 1 / joint_key_value(jk["deep"], jk["flex"])
            ref = me.shape_keys.reference_key.data
            for i, dv in enumerate(extra):
                if (dv[0] or dv[1] or dv[2]) and (ref[i].co.x > 0) == (sd == "Left"):
                    key.data[i].co = key.data[i].co + Vx(dv) * sc
    print("%s keys: %d verts" % (prefix, moved))


def knee_flex(rig, side, prefix="Knee_"):
    """Knee (or elbow) flexion (deg) now: angle between the upper and lower bones, as HeavyArmour.KneeFlex."""
    p = rig.pose.bones
    h, k, f = (rig.matrix_world @ p[side + n].head for n in JOINT_KEYS[prefix][:3])
    return math.degrees((k - h).angle(f - k, 0.0))


def cuisse(T, s_top, g, st, mats, under_of):
    """Left thigh wrap of the boot: over st['cuisse'], bottom under the top knee lame across its span (room measured)
    and rising round past it, top on the boot line sweeping up outside and down inside, ends rounded; rim on all
    edges but the tucked bottom. 100 % UpperLeg."""
    D2R = al.D2R
    e, th, tk = st["ease"], st["thick"], st["cuisse_tuck"]
    p0, p1 = (a * D2R for a in st["cuisse"])
    t0, t1, up = g["t0"], g["t1"], g["up"]
    rw, ra = st["ridge_w"] * D2R, st["ridge_at"] * D2R
    er = st["end_round"] * D2R
    past = lambda t: max(t0 - t, t - t1, 0.0)  # noqa: E731  (rad past the lame's span)
    endk = lambda t: al.smooth(1 - min(t - p0, p1 - t) / er)  # noqa: E731  (1 at an end)
    lo = lambda t: up(min(max(t, t0), t1)) - tk + st["past_rise"] * al.smooth(past(t) / 0.35) + st["end_rise"] * endk(t)  # noqa: E731
    hi = lambda t: (s_top + st["top_tuck"] - st["inner_drop"] * al.smooth((-t / D2R - 15) / 33)  # noqa: E731
                    + st["outer_rise"] * al.smooth((t / D2R - 20) / 70) - st["end_drop"] * endk(t))
    ts = np.linspace(t0, t1, 31)
    cap = gk.room(T, lambda t: lo(t) + 0.5 * tk, under_of, ts)

    # the cover counts the trousers (gk.frames) the bare thigh has not: the ends would stand ~8 mm off the skin and
    # read edge-on from behind (round 3 reviewer); over end_round they come down to st['end_hug'] off the skin
    hug = st["end_hug"] - sum(al.PANTALON[k] for k in ("ease", "folds", "thick"))

    def push(t, s, v):
        p = e + st["ridge"] * max(0.0, 1 - abs(t - ra) / rw) * al.smooth((s - lo(t) - tk - 0.006) / 0.02)
        if t0 <= t <= t1:   # under the top lame: down to its room
            p += (min(p, max(0.002, cap(t) - th - ab.SEAM)) - p) * (1 - al.smooth((s - lo(t) - tk) / 0.012))
        return p + (hug - p) * endk(t)
    bm, rows = ab.grid(T, p0, p1, 56, lo, hi, al.NG["cuisse_rows"], push)
    pp.outward(bm, T.origin(0, s_top / 2))
    ab.rim(bm, {v for v in rows["lo"] if t0 <= gk._ph(T, v.co) <= t1})     # tucked under the lame: no lip
    ob = ab.obj(bm, "quijote", mats, {"LeftUpperLeg": 1.0})
    ab.harden(ob, th)
    return ob


def greave(S, F, kst, st, mats, over, extra=()):
    """gotica_piernas.greave, plain (no cusp), whose top flares out KNEE['back_flare'] round the back (room for the
    mail) and has no top rivets (they floated off the plate); front top butting the last knee lame (both on the shin)."""
    D2R = al.D2R
    e, th = st["ease"], st["thick"]
    g = gk.cop_geom(kst)
    edge, t0, t1 = g["down"], g["t0"], g["t1"]
    pc = kst["cop"][0]
    reach = (t1 - t0) / 2 / D2R
    sb, dip = st["bottom"]
    rw = st["ridge_w"] * D2R
    ang = lambda t: abs((t / D2R - pc + 180) % 360 - 180)  # noqa: E731
    front = lambda t: edge(min(max(t, t0), t1)) + st["tuck"]  # noqa: E731
    fall = lambda t: al.smooth((ang(t) - reach * 0.97) / st["fall"])  # noqa: E731  (0 under the lame, 1 at the back)
    top = lambda t: front(t) + (st["back"] - front(t)) * fall(t)  # noqa: E731
    bot = lambda t: sb - dip * (0.5 + 0.5 * math.cos(t)) ** 2  # noqa: E731

    def push(t, s, v):
        u = (1 - v - st["flare_from"]) / (1 - st["flare_from"])
        p = e + st["ridge"] * max(0.0, 1 - abs(t) / rw) * al.smooth((front(t) - s - 0.02) / 0.03) + st["flare"] * al.smooth(u)
        return p + KNEE["back_flare"] * fall(t) * (1 - al.smooth((top(t) - s) / KNEE["band"]))
    bm, rows = gb.cgrid(S, gb.columns(-math.pi, math.pi, 2 * math.pi / gk.NG["ring"]), bot, top, al.NG["greave_rows"], push)
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-5)      # close the ring
    pp.outward(bm, S.origin(0, sb / 2))
    ab.rim(bm)          # its top rides over the last lame: rimmed all round
    out = [ab.obj(bm, "greba", mats, {"LeftLowerLeg": 1.0})]
    ab.harden(out[0], th)
    bm = bmesh.new()
    for t in (st["hinge"] * D2R, -st["hinge"] * D2R):
        s = bot(t) + 0.04
        ab.rivet(bm, S.point(t, s, push(t, s, 0.5) + th), S.direction(t, s), {"LeftLowerLeg": 1.0})
    out.append(ab.obj(bm, "greba_remaches", mats))
    return out + list(extra) + al.sabaton(F, st["escarpe"], mats)


def mail_maps():
    """Tiling mail maps for URP Lit (numpy, nothing downloaded) in pp.MAPS as malla_base/_ms/_nor.png: staggered
    rows of rings (each links two above and two below, 4-in-1), each ring a torus height field tilted the other way
    every row; dark steel, black in the holes, glossy on the wire; OpenGL normal from the height."""
    nr, n, tilt = MAIL_RINGS
    px = n / nr                         # ring pitch; rows every half pitch
    R, wr = 0.47 * px, 0.12 * px        # ring radius (to the wire centre), wire radius
    y, x = np.mgrid[0:n, 0:n] + 0.5
    h = np.zeros((n, n))
    for j in range(2 * nr):
        cy, sg = (j + 0.5) * px / 2, 1 if j % 2 else -1
        for i in range(nr):
            cx = (i + 0.5 + 0.5 * (j % 2)) * px
            dx = (x - cx + n / 2) % n - n / 2
            dy = (y - cy + n / 2) % n - n / 2
            t = wr * wr - (np.hypot(dx, dy) - R) ** 2
            ring = np.where(t > 0, np.sqrt(np.maximum(t, 0)) + tilt * wr * (1 + sg * dx / R), 0.0)
            h = np.maximum(h, ring)
    k = h / h.max()
    os.makedirs(pp.MAPS, exist_ok=True)
    out = {q: os.path.join(pp.MAPS, "malla_%s.png" % q) for q in ("base", "ms", "nor")}
    lit = np.where(k > 0, 0.35 + 0.65 * k, 0.12)[..., None]      # holes dark (what shows through is the padding)
    pp._save(np.dstack([np.array(MAIL_MAT["col"]) * lit, np.ones((n, n))]), (n, n), out["base"], True)
    pp._save(np.dstack([np.full((n, n), MAIL_MAT["metal"])] * 3 + [np.where(k > 0, 0.30 + 0.40 * k, 0.05)]),
             (n, n), out["ms"], False)
    gx = (np.roll(h, -1, 1) - np.roll(h, 1, 1)) / 2
    gy = (np.roll(h, -1, 0) - np.roll(h, 1, 0)) / 2     # Blender image rows go up: +y is up (OpenGL)
    nv = np.dstack([-gx, -gy, np.ones((n, n))])
    nv /= np.linalg.norm(nv, axis=2, keepdims=True)
    pp._save(np.dstack([0.5 * nv + 0.5, np.ones((n, n))]), (n, n), out["nor"], False)
    return out


def mail(body, st, plates, knee_xy):
    """Both knees' mail ring: the leg skin between st['lo'] and st['hi'] (as femenina_faldas.medias), one subdivision,
    pushed st['ease'] out (never closer than st['gap'] under the nearest surface of plates, rest pose), rolled lips,
    st['thick'] solid. The body's weights (bends with the knee), but 100 % shin under the greave (plates[1])."""
    from mathutils.bvhtree import BVHTree
    under = [BVHTree.FromPolygons([o.matrix_world @ v.co for v in o.data.vertices], [p.vertices[:] for p in o.data.polygons])
             for o in plates]
    me = body.data.copy()
    ob = bpy.data.objects.new("malla", me)
    bpy.context.scene.collection.objects.link(ob)
    ob.shape_key_clear()
    gi = {g.name: g.index for g in body.vertex_groups}
    want = {gi[sd + b] for sd in ("Left", "Right") for b in ("UpperLeg", "LowerLeg")}
    skin = ab.skin_slot(me)
    ok = [sum(g.weight for g in v.groups if g.group in want) > 0.5 for v in me.vertices]
    bm = bmesh.new()
    bm.from_mesh(me)
    bmesh.ops.delete(bm, geom=[f for f in bm.faces if f.material_index != skin
                               or not all(ok[v.index] for v in f.verts)], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.remove_doubles(bm, verts=bm.verts[:], dist=1e-4)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-5,
                           plane_co=(0, 0, st["lo"]), plane_no=(0, 0, 1), clear_inner=True)
    kx, ky = knee_xy
    d0 = min(abs(a) for a in RODILLERA["cuisse"]) * al.D2R

    def top(x, y):          # hi under the wrap, dipping st['back_drop'] behind between its ends (cut as brief())
        a = abs(math.atan2(abs(x) - kx, -(y - ky)))
        return st["hi"] - st["back_drop"] * al.smooth((a - d0 + 0.15) / (math.pi - d0))
    oz = bm.verts.layers.float.new("oz")
    for v in bm.verts:
        v[oz] = v.co.z
        v.co.z -= top(v.co.x, v.co.y)
    bmesh.ops.bisect_plane(bm, geom=bm.verts[:] + bm.edges[:] + bm.faces[:], dist=1e-6,
                           plane_co=(0, 0, 0), plane_no=(0, 0, -1), clear_inner=True)
    for v in bm.verts:
        v.co.z = v[oz]
    bm.verts.layers.float.remove(oz)
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bmesh.ops.subdivide_edges(bm, edges=bm.edges[:], cuts=1, use_grid_fill=True)
    bm.normal_update()
    for v in bm.verts:
        e = st["ease_in"] + (st["ease"] - st["ease_in"]) * al.smooth((v.co.z - st["lo"]) / st["tuck"])
        room = [(t.find_nearest(v.co, 0.05)[3] or 0.05) - st["thick"] - gp for t, gp in zip(under, (st["gap"], st["gap_greave"]))]
        # over the stockings (floor) except where the greave is tighter: inside the greave the plate wins (hidden)
        v.co += v.normal * max(0.0, min(max(st["floor"], min(e, room[0])), room[1]))
    dl = bm.verts.layers.deform.active
    for v in bm.verts:      # under the greave: rigid on the shin with it (skin weights let the bent knee push the greave's
        ll = gi[("Left" if v.co.x > 0 else "Right") + "LowerLeg"]    # top through the mail, 6 mm, ~250 faces)
        if under[1].ray_cast(v.co, v.normal, st["shin_reach"])[0] is not None:
            v[dl].clear()
            v[dl][ll] = 1.0
            continue
        near = under[1].find_nearest(v.co, st["shin_band"])    # just over the greave's top: towards the shin (round 4: the
        if near[0] is not None:                                 # bent knee drew the skin-weighted mail 8 mm over its rim)
            k = 1 - near[3] / st["shin_band"]
            ws = {g: w * (1 - k) for g, w in v[dl].items()}
            ws[ll] = ws.get(ll, 0.0) + k
            v[dl].clear()
            for g, w in ws.items():
                v[dl][g] = w
    for f in bm.faces:
        f.material_index = 0
    roll = pm.ROLL
    pm.ROLL = st["hem"]
    pp.pm_roll_edges(bm, [e for e in bm.edges if e.is_boundary])
    pm.ROLL = roll
    bm.to_mesh(me)
    bm.free()
    me.materials.clear()
    me.materials.append(bpy.data.materials.get("malla") or pp.pbr_mat("malla", dict(MAIL_MAT, maps=mail_maps())))
    ab.harden(ob, st["thick"], clamp=False)     # one material: no rim offset
    used = {x.group for v in me.vertices for x in v.groups if x.weight > 0}
    for g in [g for g in ob.vertex_groups if g.index not in used]:
        ob.vertex_groups.remove(g)
    pp.world_uv(ob)
    print("mail: z %.2f..%.2f, %d verts, %d tris" % (st["lo"], st["hi"], len(me.vertices),
                                                    sum(len(p.vertices) - 2 for p in me.polygons)))
    return ob


def kit_legs(body, peto, rig, mats, C, kit, fin):
    """Belt kits: cinturon (belt, its front plate, hip plates unless a skirt) and falda (plate skirt).
    The skirt hangs from the belt (crop top) or straight from the breastplate (full peto, no belt)."""
    out = {}
    parts = []
    if kit["top"] == "corto":
        parts = belt(C, dict(BELT, plate=BELT_PLATE if kit.get("buckle") else None), mats)
        # measure the whole ring: on the left half alone the blurred edge rose into the misses at x = 0
        # (a tab of the first skirt lames stood above the belt, front and back)
        tmp = bpy.data.objects.new("cinturon_medida", parts[0].data.copy())
        bpy.context.scene.collection.objects.link(tmp)
        tmp = ab.mirrored(tmp, rig)
        edge = peto_edge(tmp, C)
        bpy.data.objects.remove(tmp)
        if not kit.get("skirt"):
            parts += hip_plate(C, edge, HIP_BELT, mats)
    else:
        edge = peto_edge(peto, C)
    if kit.get("skirt"):
        out["falda"] = fin(plate_skirt(C, edge, dict(SKIRT, **kit["skirt"]), mats, skin_weights(body, SKIN_BONES)),
                           "falda_placas")
    if parts:
        out["cinturon"] = fin(parts, "cinturon")
    return out


def pose_sit(r, k):
    """al.pose_sit with the hips dropped to this body's knee height."""
    pg.pose_arms_down(r, k)
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -SIT_DROP)) @ pb.matrix
    bpy.context.view_layer.update()
    for sd in ("Left", "Right"):
        pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -90)
        pg.rotw(r, sd + "LowerLeg", (1, 0, 0), 90)


def pose_sit45(r, k):
    """Halfway to sitting: thighs 45 deg forward, knees 45, hips half way down (Sit keys at 0.5)."""
    pg.pose_arms_down(r, k)
    pb = r.pose.bones["Hips"]
    pb.matrix = Matrix.Translation((0, 0, -SIT_DROP / 2)) @ pb.matrix
    bpy.context.view_layer.update()
    for sd in ("Left", "Right"):
        pg.rotw(r, sd + "UpperLeg", (1, 0, 0), -45)
        pg.rotw(r, sd + "LowerLeg", (1, 0, 0), 45)


# ------------------------------------------------------------------ seated skirt: corrective keys
# Rigid lames on linear skinning cannot both follow the thigh and rest on it: seated, the skirt floated
# 3-6 cm over the lap and its back went through the seat (533 verts inside the body). Sit_L / Sit_R hold
# the 90 deg sitting shape of the lames weighted to that thigh; Unity drives each with its thigh:
# weight = clamp01((thigh_flex - 35) / (90 - 35)) (SIT_FLEX, book 18; with flex / 90 walking and the guard,
# 32 deg, took 0.36 of a key built for 90 and lames stuck out or went in). The sat shape, from the skinned sitting pose (small
# deltas: the key blends sanely at 45 deg and walking): each lame, as a rigid block, turns about its top
# edge (hinge) and, if no turn clears the body and the seat plane, slides out (out from the hips axis and
# up) the least it can; among those, the lowest (gravity: it rests on the thigh, hangs beside it, lies on
# the seat). A lower tier first takes the move of the lame above it (stacked like scales, book 4.4). What
# is still inside after that (the hinge zone in the groin fold) is pushed out vertex by vertex.
SIT_FLEX = (35.0, 90.0)     # thigh flexion (deg) where the Sit keys start and reach 1
SIT_KEY = dict(
    clear=0.003,            # inner face over the skin for the bottom tier; each tier above + thick + SEAM
    hinge=0.02,             # rigid contact is ignored this close to the hinge (tucked under the belt)
    span=75, step=2.5,      # most a lame turns about its hinge (deg), search step (refined to 0.5)
    slide=0.06, cuts=7,     # most a lame slides out (m), bisection steps
    slide_top=0.05, span_top=110,   # a top front lame (rigid start on Hips) turns onto the lap
    rest=3.0,               # cost of 1 m of gap between a front lame and the thigh (the cost is the mean
                            # move from the skinned shape, m: the least correction, so the key blends sanely)
    near=0.002,             # a front lame this close to its clearance rests on the thigh
    deep=20.0,              # cost of 1 m still inside after the most slide
    up=0.17,                # sine of the most a lame may point up from the hinge (10 deg); past it, cost 1/unit
    touch=0.0005,           # a sampled vertex this far past its stop is a contact
    sub=3,                  # every sub-th vertex in the search
)


def thigh_flex(rig, side):
    """Forward flexion (deg) of side's thigh in Hips space, 0 at rest, + forward (VRoid faces -Y)."""
    hp, hb = rig.pose.bones["Hips"], rig.data.bones["Hips"]
    Rh = (hp.matrix @ hb.matrix_local.inverted()).to_3x3()
    # hip to knee (UpperLeg head to LowerLeg head): VRoid bone tails do not point along the limb
    bn, pbn = rig.data.bones, rig.pose.bones
    rest = bn[side + "LowerLeg"].head_local - bn[side + "UpperLeg"].head_local
    now = Rh.inverted() @ (pbn[side + "LowerLeg"].head - pbn[side + "UpperLeg"].head)
    ang = lambda d: math.degrees(math.atan2(-d.y, -d.z))  # noqa: E731
    return ang(now) - ang(rest)


def drive_sit_keys(rig, objs):
    """Set Sit_L / Sit_R and Knee_L / Knee_R from the current pose, as Unity will."""
    for o in objs:
        kb = o.data.shape_keys.key_blocks if o.data.shape_keys else {}
        for sd in ("Left", "Right"):
            if "Sit_" + sd[0] in kb:
                f = (thigh_flex(rig, sd) - SIT_FLEX[0]) / (SIT_FLEX[1] - SIT_FLEX[0])
                kb["Sit_" + sd[0]].value = min(1.0, max(0.0, f))
            for px, j in JOINT_KEYS.items():
                if px + sd[0] in kb:
                    v = joint_key_value(knee_flex(rig, sd, px), j[3]["flex"])
                    kb[px + sd[0]].slider_max = max(kb[px + sd[0]].slider_max, v)   # files keyed before: max 1
                    kb[px + sd[0]].value = v


def bare_body(body):
    """BVH and face normals of the posed body without arms and hands (al.poke_bare's filter)."""
    arm = {g.index for g in body.vertex_groups if any(k in g.name for k in al.ARM_BONES)}
    w = [sum(x.weight for x in v.groups if x.group in arm) for v in body.data.vertices]
    return ab.tree(body, lambda vs: sum(w[i] for i in vs) / len(vs) < 0.5, normals=True)


def inside(bvh, p):
    """p inside the body: odd number of crossings straight down. The nearest face's normal is not enough
    seated: between the thighs and in the groin it calls points in the gap 'inside' (8 cm deep)."""
    n, o, down = 0, p.copy(), Vector((0, 0, -1))
    for _ in range(16):
        hit = bvh.ray_cast(o, down, 3.0)[0]
        if hit is None:
            break
        n += 1
        o = hit + down * 1e-5
    return n % 2 == 1


def poke_rays(body, ob):
    """Vertices of ob more than 2 mm inside the body without arms, by the downward ray test (inside())."""
    bvh, _ = bare_body(body)
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    bad = 0
    for v in me.vertices:
        p = ob.matrix_world @ v.co
        loc, _, _, dist = bvh.find_nearest(p, 0.3)
        bad += loc is not None and dist > 0.002 and inside(bvh, p)
    ev.to_mesh_clear()
    return bad


def seat_z(body, rig):
    """Seat plane of the current pose: the lowest posed point of the buttocks and thighs near the hip
    (from 5 cm in front of the hip joint back; the bent knee hangs lower)."""
    yl = (rig.matrix_world @ rig.pose.bones["LeftUpperLeg"].head).y
    low = {g.index for g in body.vertex_groups if any(k in g.name for k in ("LowerLeg", "Foot", "Toes"))
           or any(k in g.name for k in al.ARM_BONES)}
    keep = [sum(x.weight for x in v.groups if x.group in low) < 0.5 for v in body.data.vertices]
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    vs = me.vertices    # an outline (solidify) adds its shell after the body's own vertices
    z = min(p.z for p in (body.matrix_world @ vs[i].co for i in range(len(keep)) if keep[i]) if p.y > yl - 0.05)
    ev.to_mesh_clear()
    return z


def sit_keys(ob, body, rig, st, sk=SIT_KEY):
    """Add Sit_L / Sit_R to the plate skirt ob (rest pose, rigged; 'lame' attribute from plate_skirt)."""
    from mathutils.kdtree import KDTree
    me = ob.data
    n = len(me.vertices)
    ids = [0] * n
    me.attributes["lame"].data.foreach_get("value", ids)
    rest = [v.co.copy() for v in me.vertices]
    on = [j for j in range(n) if ids[j]]
    assert on, "sit_keys: no lame ids (attribute lost in join?)"
    kd = KDTree(len(on))
    for j in on:
        kd.insert(rest[j], j)
    kd.balance()
    for j in range(n):
        if not ids[j]:      # rivets ride their lame
            ids[j] = ids[kd.find(rest[j])[1]]
    gl = next(g.index for g in ob.vertex_groups if g.name == "LeftUpperLeg")
    xs = [rest[v.index].x for v in me.vertices for g in v.groups if g.group == gl and g.weight > 0]
    lx = 1 if sum(xs) > 0 else -1       # side of the character's left (a few rivet verts sit at x ~ 0)
    print("sit keys: LeftUpperLeg lames at x %.3f .. %.3f" % (min(xs), max(xs)))
    lames = {}
    for j in range(n):
        lames.setdefault((ids[j], rest[j].x * lx > 0), []).append(j)

    pg.reset_pose(rig)
    pose_sit(rig, 1.0)
    dg = bpy.context.evaluated_depsgraph_get()
    ev = ob.evaluated_get(dg)
    skinned = [ob.matrix_world @ v.co for v in ev.to_mesh().vertices]
    ev.to_mesh_clear()
    bvh, nrms = bare_body(body)
    zs = seat_z(body, rig)
    hc = rig.pose.bones["Hips"].head
    h0 = rig.data.bones["Hips"].head_local

    def depth(p):           # signed distance to the skin (+ outside)
        loc, _, i, dist = bvh.find_nearest(p, 0.3)
        return 1.0 if loc is None else (-dist if inside(bvh, p) else dist)

    # the seat only stops what is behind the hip joints: side lames hang beside the thigh (no tutu)
    yl = rig.pose.bones["LeftUpperLeg"].head.y
    behind = lambda q: al.smooth((q.y - yl) / 0.04)  # noqa: E731
    step = st["thick"] + ab.SEAM
    T, target, pushed, base = {}, list(skinned), 0, {}
    Mh = ob.matrix_world @ rig.pose.bones["Hips"].matrix @ rig.data.bones["Hips"].matrix_local.inverted()
    for key in sorted(lames):
        vs = lames[key]
        k = (key[0] - 1) // 100
        parent = T.get((key[0] - 100, key[1]))
        cl = sk["clear"] + (st["rows"] - 1 - k) * step
        zt = max(rest[j].z for j in vs)
        P = parent if parent else Matrix.Identity(4)    # the lame above's move
        cen = sum((rest[j] for j in vs), Vector()) / len(vs)
        tl = math.atan2(abs(cen.x - h0.x), -(cen.y - h0.y))     # lame angle from the front (rad)
        front = al.smooth((math.cos(tl) - 0.2) / 0.5)           # rests on the thigh: front lames only
        # a top front lame starts hanging rigid on Hips and turns forward onto the lap: its skinned shape is
        # bent by the groin weights (slid out of the thigh, its upper half stood up over the belt); rigid on
        # the thigh it swings about the hip joint and its top lands behind the waist
        rigid = k == 0 and front > 0.5
        for j in vs:
            base[j] = Mh @ rest[j] if rigid else skinned[j]
        skin0 = [base[j] for j in vs]
        pts = [P @ p for p in skin0]
        lim, span = (sk["slide_top"], sk["span_top"]) if rigid else (sk["slide"], sk["span"])
        top = [pts[m] for m, j in enumerate(vs) if rest[j].z > zt - 0.006]
        a, b = max(((p, q) for p in top for q in top), key=lambda pq: (pq[0] - pq[1]).length)
        ax, c = (b - a).normalized(), (a + b) / 2
        far = [al.smooth(((p - c) - ax * (p - c).dot(ax)).length / sk["hinge"]) for p in pts]
        out = Vector((c.x - hc.x, c.y - hc.y, 0.0))
        out = (out.normalized() + Vector((0, 0, 1))).normalized()
        samp = range(0, len(pts), sk["sub"])

        def worst(deg, sl):     # deepest sampled vertex past its stop (m)
            R = Matrix.Rotation(math.radians(deg), 3, ax)
            w_ = 0.0
            for m in samp:
                q = c + R @ (pts[m] - c) + out * sl
                w_ = max(w_, behind(q) * (zs + cl - q.z))
                if far[m] > 0:
                    w_ = max(w_, far[m] * (cl - depth(q)))
            return w_

        def place(deg):         # (cost, slide): the least slide that clears this turn; cost = how far the
            lo, hi = 0.0, lim           # lame moves from its skinned place + a gap over the thigh (front)
            if worst(deg, 0.0) > sk["touch"]:
                for _ in range(sk["cuts"]):
                    mid = (lo + hi) / 2
                    lo, hi = (mid, hi) if worst(deg, mid) > sk["touch"] else (lo, mid)
                sl = hi
            else:
                sl = 0.0
            R = Matrix.Rotation(math.radians(deg), 3, ax)
            move, gap, tip = 0.0, 1.0, Vector()
            for m in samp:
                q = c + R @ (pts[m] - c) + out * sl
                move += (q - skin0[m]).length
                tip += q - c - out * sl
                if front > 0 and far[m] > 0.99:
                    gap = min(gap, depth(q) - cl)
            up = max(0.0, tip.normalized().z - sk["up"])    # a lame never points up (seated, the groin
            return move / len(samp) + sk["rest"] * front * max(0.0, gap - sk["near"]) + up                 + sk["deep"] * worst(deg, sl), sl     # weights did); deep: no slide up to lim clears it
        grid = np.arange(-span, span + 1e-6, sk["step"])
        best = min(grid, key=lambda d: place(d)[0])
        best = min(np.arange(best - sk["step"], best + sk["step"] + 1e-6, 0.5), key=lambda d: place(d)[0])
        cost, sl = place(best)
        Tk = Matrix.Translation(out * sl) @ Matrix.Translation(c) @ Matrix.Rotation(math.radians(best), 4, ax) @ Matrix.Translation(-c) @ P
        T[key] = Tk
        for j in vs:
            q = Tk @ base[j]
            loc, _, i, dist = bvh.find_nearest(q, 0.3)
            if loc is not None and inside(bvh, q):      # left over (hinge zone): out along the skin normal
                q = loc + nrms[i] * min(cl, sk["clear"] + 0.001)
                pushed += 1
            target[j] = q
        print("sit key lame %3d %s tier %d (%3.0f deg, front %.2f): turn %6.1f deg, slide %4.1f mm, cost %.4f" % (
            key[0], "L" if key[1] else "R", k, math.degrees(tl), front, best, 1000 * sl, cost))

    # back to rest with the weights (ab.unpose): r = (sum w M)^-1 p
    M = {pb.name: pb.matrix @ rig.data.bones[pb.name].matrix_local.inverted() for pb in rig.pose.bones}
    names = {g.index: g.name for g in ob.vertex_groups}
    back = []
    for j, v in enumerate(me.vertices):
        tot = sum(g.weight for g in v.groups)
        acc = Matrix.Diagonal((0, 0, 0, 0))
        for g in v.groups:
            acc = acc + M[names[g.group]] * (g.weight / tot)
        back.append(acc.inverted() @ (ob.matrix_world.inverted() @ target[j]))
    pg.reset_pose(rig)
    if not me.shape_keys:
        ob.shape_key_add(name="Basis", from_mix=False)
    for sd, left in (("L", True), ("R", False)):
        kb = ob.shape_key_add(name="Sit_" + sd, from_mix=False)
        for j in range(n):
            kb.data[j].co = back[j] if (rest[j].x * lx > 0) == left else rest[j]
        kb.value = 0.0
    me.attributes.remove(me.attributes["lame"])
    pose_sit(rig, 1.0)      # check: the keys at 1 in the sitting pose give the target
    drive_sit_keys(rig, [ob])
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    em = ev.to_mesh()
    err = max((ob.matrix_world @ v.co - target[j]).length for j, v in enumerate(em.vertices))
    ev.to_mesh_clear()
    pg.reset_pose(rig)
    drive_sit_keys(rig, [ob])
    assert err < 1e-3, "sit keys: round trip off by %.4f m" % err
    moved = sum(1 for j in range(n) if (back[j] - rest[j]).length > 1e-4)
    print("sit keys: %d of %d verts move, %d pushed out one by one, seat z %.3f" % (moved, n, pushed, zs))


# ------------------------------------------------------------------ assembly

def build(body, peto, rig, mats, keys=True, kit=None):
    """kit (femenina_variantes.archetype): None = the base (belly plate + hip plates, thigh-high boots);
    else top 'completa'/'corto', skirt (SKIRT overrides) or None, buckle, boots ('muslo'/'rodilla')."""
    pg.reset_pose(rig)
    ab.UNDER[:] = []        # no shirt under the female peto yet
    out = {"pantalon": brief(body, rig, PANTALON, "pantalon" + SUFFIX, keys)}
    under = [body, out["pantalon"]]
    T, Kc, S = gk.frames(rig, body)     # al.frames with a taller knee cover (the lames reach s -0.13)
    fin = lambda parts, n: ab.finish(parts, n + SUFFIX, body, rig, False)  # noqa: E731  (male keys off)
    if kit is None or (kit["top"] == "completa" and not kit.get("skirt")):
        C = hip_cover(under)
        skin = skin_weights(body, SKIN_BONES)
        edge = peto_edge(peto, C)
        parts = belly_plate(C, edge, PLATE, mats, skin)
        parts += hip_plate(C, edge, HIP, mats)
        out["faldar"] = fin(parts, "faldar")
    else:
        C = hip_cover(under, zr=(CROTCH - SKIRT_MAX_DROP - 0.04, 1.14 * K))   # down past the skirt's hem
        out.update(kit_legs(body, peto, rig, mats, C, kit, fin))
    # thigh wrap: its top on the boot top line
    s_top = al.s_of(T, BOOT_TOPS[kit["boots"]] if kit else BOOT_TOP) - RODILLERA["top_tuck"]
    rod = fin(knee(T, Kc, s_top, RODILLERA, mats), "rodilleras")
    deep = fin(knee(T, Kc, s_top, RODILLERA, mats, deep=True), "rodilleras_hondo")    # same topology, lames reaching on
    slide = np.array([b.co - a.co for a, b in zip(rod.data.vertices, deep.data.vertices)])
    assert len(deep.data.vertices) == len(rod.data.vertices)
    bpy.data.objects.remove(deep)
    print("knee: deep slide on %d verts, up to %.4f m" % ((np.abs(slide).sum(1) > 1e-6).sum(), np.linalg.norm(slide, axis=1).max()))
    bt = al.boot(body, BOTA, mats)
    shoe_on_foot(bt)
    F = al.foot_cover(rig, [body, bt])
    out["grebas"] = fin(greave(S, F, RODILLERA, GREBA, mats, [rod], [bt, block_heel(body, rig, mats, bt)]), "grebas")
    kh = rig.data.bones["LeftLowerLeg"].head_local
    out["rodilleras"] = ab.join([rod, mail(body, MAIL, [rod, out["grebas"]], (kh.x, kh.y))], rod.name)   # both knees' mail: already mirrored
    out["rodilleras"]["rareza"] = RARITY
    if keys:
        for k in out:
            if k != "pantalon":
                fp.copy_keys(out[k], body, rig)
    if "falda" in out:      # after the body keys: copy_keys adds its own Basis
        sit_keys(out["falda"], body, rig, dict(SKIRT, **kit["skirt"]))
    knee_keys(out["rodilleras"], rig, extra=slide)     # rod's vertices come first in the join with the mail
    for o in [peto] + list(out.values()):     # a vertex with no weight stays put when the hips move
        lone = sum(1 for v in o.data.vertices if sum(g.weight for g in v.groups) < 1e-4)
        assert lone == 0, "%s: %d unweighted verts" % (o.name, lone)
    return out


def heel(r, lift=True):
    """Apply the heel pose on top of the current one (both feet; hips raised by LIFT)."""
    for sd in ("Left", "Right"):
        for b, d in (("Foot", -HEEL_DEG), ("Toes", HEEL_DEG)):   # -X turns the toes down (measured)
            pb = r.pose.bones[sd + b]
            pb.rotation_mode = "QUATERNION"
            pb.rotation_quaternion = Quaternion((1, 0, 0), math.radians(d)) @ pb.rotation_quaternion
    bpy.context.view_layer.update()
    if lift:
        pb = r.pose.bones["Hips"]
        pb.matrix = Matrix.Translation((0, 0, LIFT[0])) @ pb.matrix
        bpy.context.view_layer.update()


def heel_lift(body, rig):
    """Measure the heel pose: the lowest posed left-foot skin point (the ball) goes on the boot sole at
    z 0. Sets LIFT, prints the numbers and writes them for Unity (TACON_JSON)."""
    rest = [v.co.copy() for v in body.data.vertices]
    foot = [i for i, c in enumerate(rest) if c.x > 0.02 and c.z < 0.06]
    pg.reset_pose(rig)
    heel(rig, lift=False)
    ev = body.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    zs = [me.vertices[i].co.z for i in foot]
    yb = max(rest[i].y for i in foot)
    heel_z = min(me.vertices[i].co.z for i in foot if rest[i].y > yb - 0.03)
    ev.to_mesh_clear()
    pg.reset_pose(rig)
    LIFT[0] = -min(zs) + BOTA["ease"] + BOTA["thick"]
    print("heel pose: foot %d deg, toes %d deg, hip lift %.4f m, skin heel bottom at %.4f m" % (
        -HEEL_DEG, HEEL_DEG, LIFT[0], heel_z + LIFT[0]))
    with open(TACON_JSON, "w", encoding="utf-8") as f:
        json.dump({
            "foot_deg": -HEEL_DEG, "toes_deg": HEEL_DEG,
            "axis_bone_local": "X of Left/RightFoot and Left/RightToes (their rest rotation is identity)",
            "axis_world_blender": "+X = the character's left; negative (foot_deg) turns the toes down",
            "hip_lift_m": round(LIFT[0], 4),
            "note": "Thick-heel boots (grebas_f) are exported in rest pose: apply these rotations to both "
                    "feet and raise Hips by hip_lift_m while they are worn; check the sign in Unity "
                    "(the FBX export turns the rig 180 deg about Z): the toes must go down.",
        }, f, indent=2)
    return LIFT[0]


def shoe_on_foot(bt):
    """Left boot shell: below SHOE_RIGID_Z (rest) the LowerLeg weight goes to Foot, fading to the skin weights
    by SHOE_BLEND_Z (Toes weights stay: the toe box bends with the toes)."""
    ll, ft = bt.vertex_groups["LeftLowerLeg"], bt.vertex_groups["LeftFoot"]
    for v in bt.data.vertices:
        w = next((g.weight for g in v.groups if g.group == ll.index), 0.0)
        if w <= 0:
            continue
        keep = w * al.smooth((v.co.z - SHOE_RIGID_Z) / (SHOE_BLEND_Z - SHOE_RIGID_Z))
        keep = keep if keep >= SHOE_MIN_LL else 0.0
        ft.add([v.index], w - keep, "ADD")
        if keep >= SHOE_MIN_LL:
            ll.add([v.index], keep, "REPLACE")
        else:
            ll.remove([v.index])


def block_heel(body, rig, mats, boot):
    """Left block heel, built in the heel pose under the boot heel and taken back to rest through
    LeftFoot (100 %). Top: the boot's underside (measured at rest with rays from below, it curves up at
    the heel) sunk HEEL['seat'] into the sole, carried by the Foot bone like the rigid sole; base on z 0,
    a little forward and narrower; flared toward the top; a steel top-lift at the ground."""
    from mathutils.bvhtree import BVHTree
    st = HEEL
    foot = [v.co for v in body.data.vertices if v.co.x > 0.02 and v.co.z < 0.02]
    yb = max(c.y for c in foot)
    back = [c for c in foot if c.y > yb - 0.05]
    c0 = Vector((sum(c.x for c in back) / len(back), yb - st["back"], -BOTA["thick"]))
    sole = BVHTree.FromPolygons([v.co for v in boot.data.vertices], [p.vertices[:] for p in boot.data.polygons])
    pg.reset_pose(rig)
    heel(rig)
    M = rig.pose.bones["LeftFoot"].matrix @ rig.data.bones["LeftFoot"].matrix_local.inverted()
    n = 24

    def ring(c, h):
        out = []
        for k in range(n):
            a = 2 * math.pi * k / n
            r = al.superellipse(a, st["round"])
            out.append(c + Vector((h[0] * r * math.cos(a), h[1] * r * math.sin(a), 0)))
        return out

    def seated(p):          # onto the boot's underside right above p, sunk into the sole
        hit = sole.ray_cast(Vector((p.x, p.y, p.z - 0.05)), Vector((0, 0, 1)), 0.2)[0]
        assert hit is not None, "block heel top off the boot sole at %s" % (p,)
        return Vector((p.x, p.y, hit.z + st["seat"]))
    top = [M @ seated(p) for p in ring(c0, st["top"])]
    tc = sum(top, Vector()) / n
    base = ring(Vector((tc.x, tc.y - st["fwd"], 0.0)), st["base"])
    hz = tc.z
    vs = [0.0] + [st["lift"] / hz + (1 - st["lift"] / hz) * i / 8 for i in range(9)]
    bm = bmesh.new()
    rows = []
    for v in vs:            # z goes up linearly; the section widens as v^2 (flare at the top)
        rows.append([bm.verts.new(Vector((b.x + (t.x - b.x) * v * v, b.y + (t.y - b.y) * v * v, b.z + (t.z - b.z) * v)))
                     for b, t in zip(base, top)])
    for j, (a, b) in enumerate(zip(rows, rows[1:])):
        for k in range(n):
            bm.faces.new((a[k], a[(k + 1) % n], b[(k + 1) % n], b[k])).material_index = 1 if j == 0 else 2
    bm.faces.new(rows[0][::-1]).material_index = 1
    bm.faces.new(rows[-1]).material_index = 2
    bm.normal_update()
    ob = ab.obj(bm, "tacon", mats, {"LeftFoot": 1.0})
    ab.unpose(ob, rig)
    pg.reset_pose(rig)
    print("block heel: %.4f m at its top centre, base %.3f x %.3f m" % (hz, 2 * st["base"][0], 2 * st["base"][1]))
    return ob


def min_abs_x(ob):
    """Closest any vertex comes to the mid plane: under ~0.003 the two inner thigh wraps touch."""
    ev = ob.evaluated_get(bpy.context.evaluated_depsgraph_get())
    me = ev.to_mesh()
    m = min(abs((ob.matrix_world @ v.co).x) for v in me.vertices)
    ev.to_mesh_clear()
    return m


POSES = [("de pie", al.pose_stand), ("paso", al.pose_walk), ("zancada", ap.pose_lunge),
         ("rodilla 90", al.pose_knee), ("sentado", pose_sit), ("lucha", al.pose_fight)]


def sheet(body, rig, objs, scene_objs, tiles):
    os.makedirs(tiles, exist_ok=True)
    body.hide_render = False
    mods = ab.outlines(scene_objs + list(objs.values()))
    shots = [[("de pie, frente", al.pose_stand, 0, FULL), ("de pie, tres cuartos", al.pose_stand, -35, FULL),
              ("de pie, perfil", al.pose_stand, -90, FULL), ("de pie, espalda", al.pose_stand, 180, FULL)],
             [("paso", al.pose_walk, -80, FULL), ("sentado", pose_sit, -60, FULL),
              ("lucha", al.pose_fight, -40, FULL), ("pie, perfil", al.pose_stand, -90, FOOT)]]
    rows = []
    for i, row in enumerate(shots):
        line = []
        for j, (lab, fn, rz, fr) in enumerate(row):
            pg.reset_pose(rig)
            fn(rig, 1.0)
            heel(rig)
            line.append(ap.tile(rig, rz, lab, os.path.join(tiles, "p%d%d.png" % (i, j)), *fr))
        rows.append(line)
    pg.reset_pose(rig)
    pg.stitch(rows, SHEET)
    line = []               # foot close-up check (not a gallery sheet): standing and walking
    for j, (lab, fn, rz, fr) in enumerate([("pie de pie", al.pose_stand, -35, FOOT), ("pie de pie", al.pose_stand, -90, FOOT),
                                           ("pie paso", al.pose_walk, -80, (0.2, 0.6))]):
        pg.reset_pose(rig)
        fn(rig, 1.0)
        heel(rig)
        line.append(ap.tile(rig, rz, lab + " cerca", os.path.join(tiles, "s%d.png" % j), *fr))
    pg.reset_pose(rig)
    pg.stitch([line], os.path.join(tiles, "pie_cerca.png"))
    ab.drop_outlines(mods)


def main(args):
    os.makedirs(ap.OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=PETO_BLEND)
    ob = bpy.data.objects
    body, rig, peto = ob["humano_f"], ob["humano_f_rig"], ob[fp.NAME]
    assert rig.matrix_world == Matrix.Identity(4)
    mats = list(peto.data.materials[:3])
    heel_lift(body, rig)
    objs = build(body, peto, rig, mats, keys="nokeys" not in args)
    allp = os.path.join(ap.OUT, "piernas" + SUFFIX + ".blend")
    bpy.ops.wm.save_as_mainfile(filepath=allp)
    for lab, fn in POSES:
        pg.reset_pose(rig)
        fn(rig, 1.0)
        heel(rig)
        al.report_poke(body, peto, objs, lab)
        print("poke %-12s %-16s faldar inside rodilleras %d; thigh wraps: closest to x = 0 %.4f" % (
            "", lab, ab.poke(objs["rodilleras"], objs["faldar"])[0], min_abs_x(objs["rodilleras"])))
    pg.reset_pose(rig)
    if "nosheet" not in args:
        sheet(body, rig, objs, [body, peto], os.path.join(ap.OUT, "_tiles_fem_piernas"))
    if "export" in args:
        import gotica_casco as gc     # ap.export with custom props: rodilleras_f carries 'rareza'
        for p in al.PIECES:
            name = p + SUFFIX
            bpy.ops.wm.open_mainfile(filepath=allp)
            for q in al.PIECES:
                if q != p:
                    bpy.data.objects.remove(bpy.data.objects[q + SUFFIX])
            bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, name + ".blend"))
            fbx = os.path.join(ap.OUT, name + ".fbx")
            gc.export(bpy.data.objects["humano_f_rig"], [bpy.data.objects[name]], fbx)
            ap.verify(fbx, [name])
            print("verify %s: rareza %s, materials %s" % (name, bpy.data.objects[name].get("rareza"),
                                                          [m.name for m in bpy.data.objects[name].data.materials]))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
