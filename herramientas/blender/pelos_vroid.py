"""VRoid hairstyles fitted onto our two human bodies, one skinned FBX per style and sex.

    blender --background --factory-startup --python pelos_vroid.py [-- sheet]

Sources (CC0, see Juego/Assets/Terceros/LEEME.md): the Hair001 mesh of the VRoid
samples in descargas/vroid_cc0/ plus the HairBack cap of their body mesh, and the
HairBack cap alone of our own bases (descargas/vroid_base/). Each hair is taken in
its source rest pose, turned to face -Y like our build, and fitted onto
humano_X.blend (run personajes_vroid.py first): the bounding box of the source skin
of the head (Face_00_SKIN) is mapped onto ours (per-axis scale, corner to corner).
The VRoid spring bones (HairJoint-<guid>) are kept: added as deform bones under Head on a
copy of the body rig (same transforms as the vertices), hair weights on them kept and every
other weight summed into Head (normalised, at most 4 influences). Their spring settings
(VRM 0.x secondaryAnimation, hair groups only, radii scaled by the mean fit scale) go to
salida/Personajes/pelos/<style>/resortes_<sex>.json; styles without hair joints (the two
bases) stay 100% on Head and get no JSON.
Output: salida/Personajes/pelo_<style>_<sex>.fbx, textures in
salida/Personajes/pelos/<style>/ (named after the materials), a re-import check
against humano_X.fbx and the sheet docs/galeria/personajes/vroid_peinados.png
(every style on both bodies, front and 3/4 back). `-- sheet` only redraws it.
Long variants (table LONG, e.g. lacio_cintura from lacio_largo) are copies of a base source with their
own materials and textures (pelos/<variant>/), fitted like any style and then grown (grow()): the cards
(mesh islands) of the back and side chains (root behind the ear line, not on the crown) are stretched in
height below a start line by one smooth map, down to a body bone (waist, mid-back, shoulder blades); the
grown part is moved behind the body surface (BACK_GAP); chain joints follow and NEW_JOINTS joints
(<tip>_L1...) are added under each grown tip, the grown part weighted on them. The JSON roots stay the
base's. A variant may add options (4th LONG field): a rigid tip zone, ragged card ends, pinched card ends,
its own root filter, joints spread down the grown length. Sheet docs/galeria/personajes/vroid_peinados_largos.png
(front, side, back).
`-- largos` builds and draws only the long variants.
Braided variants (table BRAIDED, trenzas from media_melena) are copies of a base like LONG plus two classic
3-strand braids built by code (braid()): flattened tapered tubes on the hair material, interleaved over-under
along a guide from under the bob behind each ear, over the front of the shoulder, down the chest to the
UpperChest-Chest height, kept clear of the body and of the game's spring colliders; BRAID_JOINTS joints
HairJoint-trenza_<L|R>_<i> per braid (root under Head) with one extra spring group in resortes_<sex>.json; a flared
tuft under a hair tie, the tie exported as accessory adorno_<tie>_<sex>.fbx (table BRAID_TIES, solid colour, on
the braid's last joint, listed in adornos.json). `-- trenzas` builds and draws only them (vroid_trenzas.png and
the brown close-up vroid_trenzas_cerca.png).
Side tail variants (table SIDE_TAILS, colitas: lacio_largo plus the coletas twin tails) are copies of a base like LONG
plus the twin tail cards of another source (islands weighted on its chains longer than COLETA_TAIL_MIN), cut out with
their joint chains (side_tails()): fitted like their source, shrunk about the root (COLITA_LEN along, COLITA_W across),
the root sunk into the base hair high on the sides of the crown (COLITA_*) and each tail turned outward by the first
COLITA_TILT step clear of the hair, the body and the spring colliders. Their cards keep the tail source's texture as
material <style>_coleta (greyed, ends lifted, scaled to the base hair's median grey so both tint alike); joints
HairJoint-colita_<L|R>_<i> with one extra spring group (the source tail settings, radius scaled by the fit and
COLITA_W). The lazitos on each tail root (adorno_lazitos_<style>_<sex>, weighted on the root joint) are built with the
hair, not by `-- lazos`; no lazos_grandes (the pair crossed the lazitos) and no vincha copy (as trenzas).
`-- colitas` builds and draws only them (vroid_colitas.png and the brown close-up vroid_colitas_cerca.png).
Crown braid variants (table CROWNS, corona: lacio_largo plus a crown braid) are copies of a base like LONG plus one
3-strand braid (strands(), the trenzas strand code, CROWN_W wide) built by crown(): an arc ear to ear over the top just
behind the bangs, in a plane leaning forward (CROWN_TILT_DEG) through the head-skin box mid height behind the Head
bone, lying on the outer hair surface (rays toward the arc centre, running median then mean like the headband), its
ends diving under the hair behind the ears (CROWN_TUCK_DEG, CROWN_SINK); same hair material, 100% Head (no joints, no
extra spring group: the base's resortes JSON), no tie, no lazitos, no lazos_grandes (the pair sits on the braid's path),
no vincha copy. `-- corona` builds and draws only them (vroid_corona.png and the brown close-up vroid_corona_cerca.png).
Accessories (table ADORNOS: clip, crossed pins, hair ties, ribbons, white ribbon, cat ears) came baked into
the sample hairs, each on its own material and texture. They are cut out of the source hair (so the long
copies lose them too), fitted with the same per-sex map as their hair and exported alone as
salida/Personajes/adornos/adorno_<id>_<sex>.fbx with their original colour textures (not greyed: the game does
not tint them) in adornos/<id>/ and the list adornos/adornos.json (id, Spanish name, rarity, source styles).
Each accessory is weighted per mesh island like the nearest hair vertices (and keeps the hair joints it uses
plus their ancestors), so it follows its hair's springs and length bars; the headband and bare cat ears stay
100% Head. The cat ears also take the islands weighted only on their own spring chains (their dark outer side uses the
hair material) and those chains leave the hair. The bare cat ears stay exported but out of adornos.json (RESERVED:
real ears are for the demi-humans to come); the creator gets vincha_gato (table VINCHAS): the same ears plus a
headband arc (elliptical section BAND_WIDTH x BAND_THICK) over the top, BAND_CLEAR above the coletas hair surface
(measured by rays in the band plane, running median and mean: a smooth arc, spikes poke through), just in front of the ears, its ends sliding back behind
the ear bases; own material <id>_banda with a solid PNG of the ears' outer colour and a lighter top stripe.
A copy per other style, adorno_<id>_<style>_<sex>.fbx: ears moved along their direction onto that hair (seat_ears),
band measured on it (long copies on their base); the game takes it when that style is worn. Sheet vroid_vinchas.png.
Sheet docs/galeria/personajes/vroid_adornos.png: each accessory alone (vincha also on its hair), then the cut hair
of every style it came from. `-- adornos` rebuilds only the accessories (hairs untouched) and that sheet.
Ribbon bows built by code (table LAZOS, bow_mesh(): two hollow puffy loops, a wrapped knot, two V-cut tails, all closed
tubes; material <id> with a satin PNG in adornos/<id>/): lazos_grandes, a pair on the sides of the head, 100% Head,
seated on the fitted hair by rays from the head centre (seat_bow), one copy per style (long and braided copies measured
on their base) plus the common one on LAZOS_BASE; lazitos, small bows on the coletas twin tail roots and on the trenzas
ties, 100% on that hair joint and exported with every hair joint of the style (adorno_lazitos_<coletas|trenzas>_<sex>,
the common copy is the coletas one). `-- lazos` builds only them, rewrites adornos.json and draws vroid_lazos.png and
the brown close-up vroid_lazos_cerca.png (`-- lazos sheet`: only the sheets).
"""
import json
import math
import os
import re
import sys
import zlib

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bmesh  # noqa: E402
import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Matrix, Vector  # noqa: E402
from mathutils.bvhtree import BVHTree  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import comun  # noqa: E402
import personajes_vroid as pv  # noqa: E402

HEAD = "Head"
SRC_HEAD = "J_Bip_C_Head"
CC0 = os.path.join(DIR, "descargas", "vroid_cc0")
# style -> (source file, long hair?)
STYLES = {   # name -> (source, long hair?); names after the look (sheet vroid_peinados.png)
    "rapado": (os.path.join(pv.SRC, "Base_Male.glb"), False),          # slicked cap of our male base
    "engominado": (os.path.join(pv.SRC, "Base_Female.glb"), False),    # same, female base
    "despeinado": (os.path.join(CC0, "HairSample_Male.vrm"), False),   # messy spiky
    "coletas": (os.path.join(CC0, "HairSample_Female.vrm"), True),     # twin tails, cat ears
    "media_melena": (os.path.join(CC0, "AvatarSample_D.vrm"), True),   # straight bob, blunt bangs, clip
    "rodetes": (os.path.join(CC0, "AvatarSample_E.vrm"), False),       # bob with two side buns
    "flequillo": (os.path.join(CC0, "AvatarSample_F.vrm"), False),     # short layered, side bangs, ribbons
    "melena": (os.path.join(CC0, "AvatarSample_G.vrm"), True),         # to the shoulders, high side tail
    "lacio_largo": (os.path.join(CC0, "Sendagaya Shino.vrm"), True),   # long straight, down the back
    "alborotado": (os.path.join(CC0, "Sakurada Fumiriya.vrm"), False), # male, tousled to the nape
}
TIP_ZONE = 0.3          # media_melena_larga: bottom fraction of the stretched source depth translated, not stretched
TIP_BLEND = 0.3         # the stretch fades out over this fraction of the stretch window above the tip zone
RAMP_SAMPLES = 2001     # samples of the numeric stretch integral (with a tip zone)
RAGGED = 0.03           # m: each grown card ends up to this much higher or lower than the line (seeded per card)
PINCH_END = 0.5         # despeinado_largo: card width at its end vs the start line (separate locks)
BOB_TIP_END = 0.2       # media_melena_larga: card width at its very end (pointed tips, not square-cut blocks)
BOB_TIP_LEN = 0.25      # ... tapered over this bottom fraction of each card's length below the start line
PINCH_BINS = 12         # height bins of a card's centre line for the pinch
MANE_GROW_BACK = 0.62   # despeinado_largo: its back chains root behind the head-box middle; at 0.5 the side chains grew too and
#                        lay over the shoulder like a strap once the arms are down (author, 2026-11-23)
MANE_ROOT_MAX = 1.05    # ... and up to the crown (one back chain roots at 0.97); the ahoge (1.13) stays short
# long variants: copies of a base whose back and side cards are grown (grow()); name -> (base style, body
# bone whose height the lowest grown tip reaches, stretch start as a fraction of the head-skin box height
# above its bottom: higher for short bases, so the stretch spreads over more of the card)
LONG = {
    "lacio_cintura": ("lacio_largo", "Spine", 0.30),             # straight, down to the waist
    "melena_larga": ("melena", "Chest", 0.30),                   # to mid-back
    "media_melena_larga": ("media_melena", "UpperChest", 0.45,   # the bob to the shoulder blades
                           dict(tip=TIP_ZONE, ragged=RAGGED, pinch=BOB_TIP_END, pinch_len=BOB_TIP_LEN)),
    "flequillo_largo": ("flequillo", "UpperChest", 0.45,         # layered, to the shoulder blades
                        dict(redistribute=True)),
    "despeinado_largo": ("despeinado", "UpperChest", 0.70,       # male messy, loose mane
                         dict(grow_back=MANE_GROW_BACK, root_max=MANE_ROOT_MAX, ragged=RAGGED, pinch=PINCH_END)),
    # alborotado (spiky to the nape) was tried: stretched 4.8x its V gaps between spikes showed the neck
}
# optional 4th LONG field (absent: the plain map of lacio_cintura and melena_larga); keys and their constants:
#   tip: bottom fraction of the stretched depth kept unstretched, moved down rigidly (the dark tip band of the
#        cards stretched 3.5x looked striped); ragged: per-card end offset, m; pinch: card width at the end, pinch_len: over
#        that bottom fraction of the card below the start line (default all of it);
#   grow_back / root_max: GROW_BACK / GROW_ROOT_MAX of that variant; redistribute: the chain joints below the
#   start line are spread with the NEW_JOINTS new ones evenly down to the card end (they sat at the bottom)
GROW_BACK = 0.8         # grown chains have their root at least this far back in the head-skin box (0 face, 1 back)
GROW_ROOT_MAX = 0.95    # ... and below this fraction of its height: ahoge, cat ears, buns and ribbons sit higher
GROW_BLEND = 0.5        # the extra stretch builds up over this fraction of the stretched depth (no kink)
NEW_JOINTS = 3          # joints added under each grown chain tip (<tip>_L1, _L2...)
BACK_GAP = 0.012        # m: grown hair at rest stays this far behind the body surface
BACK = Vector((0, 1, 0))  # build frame: the body faces -Y
SHEET_VIEWS = ((0, "frente"), (145, "espalda"))
LONG_SHEET_VIEWS = ((0, "frente"), (90, "lado"), (180, "espalda"))
HAIR_ABOVE_TOP = (-0.005, 0.25)  # hair top above the body head top, m (sanity range; buns and ahoge stand high)
HAIR_X_CENTRE = 0.02            # m: hair bounding box centre vs head, sideways
BONE_MATCH = 1e-3               # m: Head bone of hair vs body FBX
HAIR_JOINT = "HairJoint-"       # VRoid spring bone name prefix
MAX_INFLUENCES = 4              # bone weights kept per vertex (Unity default skin quality)
MIN_BONE = 0.005                # m: shortest hair bone (Blender drops zero-length bones)
WEIGHT_SUM = 1e-3               # tolerance of the per-vertex weight sum in the check
RZ = Matrix.Rotation(math.pi, 4, "Z")
TEX = os.path.join(pv.OUT, "pelos")
# accessories baked into the sample hairs (VRoid gives each its own material and atlas): cut out of the hair of
# the style and of its long copies, exported on their own (weighted per island like the nearest hair, or 100% Head
# for whole-chain accessories and headbands), with their original colours.
# id -> (Spanish name, rarity, source style, material, whole spring chains?). With the last flag the whole
# islands weighted only on the material's own spring chains come along and those chains leave the hair
# (the dark outer side of the cat ears uses the hair material).
ADORNOS = {
    "horquilla": ("Horquilla", "Common", "media_melena", "pelo_02", False),            # red zigzag clip, temple
    "horquillas_cruzadas": ("Horquillas cruzadas", "Common", "lacio_largo", "pelo_02", False),  # blue X, temple
    "coleteros": ("Coleteros", "Common", "rodetes", "pelo_03", False),                 # ties on top of the side bunches
    "lazos": ("Lazos", "Uncommon", "flequillo", "pelo_03", False),                     # two ribbon loops on top
    "cinta": ("Cinta", "Uncommon", "melena", "pelo_03", False),                        # white ribbon down the side tail
    # real cat ears: still exported, but kept out of adornos.json (RESERVED) for the playable demi-humans to
    # come; humans get them only on the headband vincha_gato (VINCHAS), so they read as artificial
    "orejas_gato": ("Orejas de gato", "Rare", "coletas", "pelo_02", True),
}
RESERVED = {"orejas_gato"}   # cut and exported, not offered in the creator
# headbands built around a cut accessory: id -> (Spanish name, rarity, source style, accessory it carries)
VINCHAS = {"vincha_gato": ("Vincha de orejas de gato", "Rare", "coletas", "orejas_gato")}
ADORNOS_OUT = os.path.join(pv.OUT, "adornos")
BAND_WIDTH = 0.012       # m: headband width (front-back); 9 mm read as a pencil line
BAND_THICK = 0.006       # m: headband thickness (radial, what the front view shows); the section is an ellipse of these two
BAND_CLEAR = 0.0         # m: extra gap of the band inner side over the smoothed hair profile (the smoothing already lifts it ~3 mm over the median hair; 3.5 mm left it floating ~7 mm)
BAND_FRONT_GAP = 0.0015  # m: band back edge in front of the foremost ear vertex
BAND_TUCK = 0.0015       # m: band front edge this far behind the ear front face where it goes behind the ear
BAND_TUCK_DEG = 8        # degrees of arc the band runs on behind each ear once it meets it
BAND_SEGS = 72           # rings along the band
BAND_SIDES = 10          # vertices around its section
BAND_ENVELOPE_DEG = 12   # hair profile: running median then mean over +-this many degrees; tufts and ahoge poke
                         # through (a max envelope made the band a wavy wire riding every spike)
BAND_SHINE = 0.3         # lacquer highlight on top of the band texture (0 none, 1 white)
BAND_TEX = (4, 32)       # px: band texture, along x around the section
# braided variants: copies of a base (own materials and textures, like LONG) plus two 3-strand braids built by code
# (braid()), rooted under the bob behind each ear and hanging forward over the shoulders down the chest, each ending
# in a hair tie (exported apart as accessory `tie`, table BRAID_TIES) and a short flared tuft
BRAIDED = {"trenzas": dict(base="media_melena", tie="gomitas")}   # kawaii low twin braids, blunt bangs
BRAID_TIES = {"gomitas": ("Gomitas", "Common", (0.95, 0.42, 0.62))}   # id -> (Spanish name, rarity, sRGB colour)
BRAID_W = (0.043, 0.025)  # m: braid width at the top and at the tie (linear taper); 3.3-2 cm read thin, rope-like
BRAID_PERIOD = 3.2        # strand period along the braid, in braid widths (6 stitches per period)
BRAID_SWAY = 0.24         # strand side-to-side amplitude, in braid widths (0.31 left see-through gaps: keep
                          # sqrt(3) * BRAID_SWAY under 2 * STRAND_W)
BRAID_DEPTH = 0.19        # strand front-back amplitude (half the period: the over-under), in braid widths
STRAND_W = 0.28           # strand section half-axes in braid widths: across (in the braid plane) ...
STRAND_D = 0.17           # ... and through it (rounder lobes than 0.15)
BRAID_SIDES = 8           # vertices around a strand section
BRAID_RINGS = 36          # strand rings per period
BRAID_END = 0.02          # m: strands gather to BRAID_GATHER of their sway and taper over this length at each end
BRAID_GATHER = 0.3
BRAID_GAP = 0.004         # m: braid, tuft and tie surface at rest from the body (and the spring colliders)
BRAID_JOINTS = 8          # joints per braid, root to tie (HairJoint-trenza_<L|R>_<i>)
BRAID_SPRING = dict(stiffness=0.8, gravityPower=0, gravityDir=dict(x=0, y=-1, z=0), drag=0.4)  # a braid is firmer than a loose tail (0.4 swung 12 cm at a slow walk)
BRAID_HIT = 0.012         # m: spring collision radius of a braid joint (about its half depth)
# guide through: root under the bob (fraction of head half width, height above the head-skin bottom as a fraction of
# its height), exit under the bob edge at neck height, front of the shoulder, chest, tie at UpperChest minus a
# fraction of UpperChest-Chest; y in front of the body by the braid half depth + gap
# root up under the bob, neck point under the ear hanging off the neck: at 0.50 / 0.68 and 3 cm forward the braid hugged
# the side of the neck and read as growing out of it (author, 2026-11-23). Higher or wider roots cross the bob cards
BRAID_X = (0.40, 0.92, 0.85, 0.78, 0.72)
BRAID_ROOT_Z = 0.22  # root under the bob edge, up in the hollow over the nape: at 0.10 its rounded top end showed below the edge
BRAID_ROOT_BACK = 0.03  # m: root moved back (+Y) into the hollow the bob leaves over the nape
BRAID_TIE_Z = 0.35
TIE_BAND = (0.007, 0.0032)  # m: tie width along the braid, thickness
TIE_SQUEEZE = 0.0005        # m: tie inner side inside the gathered strands (snug, no gap)
TIE_SEGS = 24
# m: one lock each, around the tie, alternately outer (full flare) and inner (TUFT_INNER of it); 7 thin round locks
# looked like a sparse paint brush
TUFT_LEN = (0.088, 0.076, 0.082, 0.072, 0.09, 0.078, 0.085, 0.074, 0.08, 0.071, 0.086, 0.077)
TUFT_R = 0.005            # m: lock half width at the tie (around the tuft; flat cards, TUFT_FLAT thick), to a soft point
TUFT_FLAT = 0.45
TUFT_FLARE = 0.011        # m: how far the outer locks spread out below the tie
TUFT_INNER = 0.5
TUFT_SIDES = 6
BRAID_SHEET_TINT = (0.55, 0.36, 0.22)   # sRGB mid brown multiplied into the hair in the braid close-up
# side tail variants: copies of a base (like LONG) plus the twin tail cards of another source cut out with their joint
# chains (side_tails()), shrunk and tied high on the sides of the crown, a lazito on each root
SIDE_TAILS = {"colitas": dict(base="lacio_largo", tails="coletas")}   # kawaii two side up: loose long hair, blunt bangs
COLITA_LEN = 0.9          # tail length vs the coletas twin tail (along its root-to-tip axis): ends at the shoulder
COLITA_W = 0.6            # tail thickness across that axis (small tails; the spring hit radius scales with it)
COLITA_DEG = 48           # root on the base hair at this angle from the top (head-skin box centre, front view) ...
COLITA_BACK = 0.015       # m: ... this far behind the Head bone (the coletas roots sit ~1.5 cm behind it) ...
COLITA_SINK = 0.006       # m: ... and this far under the outer hair surface (the gathered top sits in the hair)
COLITA_ROOT_ZONE = 0.04   # m: tail parts this close to the root may dip into the hair (the lazito covers the tie)
COLITA_TILT = range(0, 42, 2)   # degrees: each tail turns outward about its root by the first step clear of the
                                # hair, the body (BRAID_GAP) and the spring colliders
COLITA_AT = 0.12          # lazito at this fraction of the tail's first bone (on the tie, not down the tail)
# crown braid variants: copies of a base (like LONG) plus one 3-strand braid (strands()) over the top of the head, ear
# to ear just behind the bangs, lying on the hair (crown()); 100% Head, no tie, no new joints
CROWNS = {"corona": dict(base="lacio_largo")}   # kawaii crown braid: loose long hair, blunt bangs
CROWN_W = 0.032           # m: braid width, constant (thinner than the 4.3 cm trenzas top: a band on the head, not a
                          # hanging braid; ~1/7 of the head width)
CROWN_Y = 0.0             # m: arc centre (head-skin box mid height) this far behind the Head bone, which sits behind the ears
CROWN_TILT_DEG = 27       # the arc plane leans forward by this from vertical: top ~6 cm behind the fringe front, ends behind the ears
CROWN_END_DEG = 100       # arc ends this far from the top, each side (just below ear-top height, behind the ear)
CROWN_TUCK_DEG = 16       # over its last degrees the braid dives under the hair ...
CROWN_SINK = 0.006        # m: ... to its centre this far under the smoothed outer hair surface (ends hidden)
CROWN_GAP = 0.0           # m: inner side over the smoothed hair profile (the running median/mean already lifts it, see BAND_CLEAR)
CROWN_SEGS = 240          # guide points along the arc
# ribbon bows built by code (bow_mesh()): id -> (Spanish name, rarity, sRGB colour, size vs the full bow)
LAZOS = {"lazos_grandes": ("Lazos grandes", "Uncommon", (0.93, 0.17, 0.55), 1.0),   # hot pink pair, sides of the head
         "lazitos": ("Lazitos", "Common", (0.90, 0.10, 0.20), 0.42)}               # red, tying coletas and trenzas
LAZOS_BASE = "media_melena"    # the common adorno_lazos_grandes_<sex> is seated on this style
LAZITOS_ON = ("coletas", "trenzas", "colitas")
# the pair of big bows only where it makes sense (author, 2026-11-21): loose girly hair, braids and twin tails; not on
# little hair (rapado, engominado), short male cuts, the side ponytail (melena) nor the buns; not colitas (the pair
# crossed its lazitos: 26-38 faces, 0.3-0.8 mm apart)
LAZOS_GRANDES_ON = ("lacio_largo", "lacio_cintura", "media_melena", "media_melena_larga", "flequillo",
                    "flequillo_largo", "trenzas", "coletas")
# full-size bow, m (~11 cm wide); its frame: knot at the origin, loops along X, up Z, front -Y, loop backs on y 0
BOW_LOOP = 0.05           # loop length from the knot centre
BOW_PINCH = 0.006         # the loop ribbon turns this far past the knot centre (hidden inside the knot)
BOW_LOOP_H = (0.014, 0.046)  # ribbon width at the knot and at the loop's outer end
BOW_LOOP_D = 0.0085       # loop hollow: front ribbon up to 2x this in front of the back one (puffy)
BOW_FULL = 0.8            # fraction of the loop length where the ribbon reaches its full width ...
BOW_TIP_ROUND = 0.2       # ... then narrows by this fraction at the outer end (rounded corners)
BOW_RISE_DEG = 12         # the loops rise outward
BOW_T = 0.0025            # ribbon thickness (at least BOW_T_MIN once scaled)
BOW_T_MIN = 0.0014
BOW_BULGE = 0.0025        # ribbon middle bowed outward from the loop hollow (round, not flat)
BOW_FOLD = 0.0012         # soft creases along the ribbon near the knot, fading toward the outer end
BOW_FOLDS = 3             # half waves across the ribbon width
BOW_KNOT = (0.008, 0.009, 0.006)  # knot half sizes: along X, Z, Y (a rounded wrap around the pinch)
BOW_KNOT_FWD = 0.4        # knot centre in front of the loop back plane, in knot half depths
BOW_TAIL = 0.04           # tail length
BOW_TAIL_W = (0.006, 0.0085)  # tail half width at the knot and at the end
BOW_TAIL_DEG = 30         # tails hang this far out from straight down
BOW_TAIL_CURL = 0.15      # tails curve outward by this fraction of their length
BOW_V = 0.007             # V cut: the tail centre ends this much shorter than its edges
BOW_SEGS = 48             # rings along a loop
BOW_RINGS = 14            # rings along a tail and the knot
BOW_SIDES = 12            # vertices around a ribbon section
BOW_TEX = (4, 32)         # px: satin texture, rows across the ribbon width
BOW_SHINE = 0.45          # satin highlight band (0 none, 1 white) ...
BOW_SHINE_V = (0.72, 0.08)  # ... at this v across the width, this wide (gaussian sigma)
BOW_EDGE = 0.18           # ribbon edges darker by this fraction
# seat: rays from a centre to the outer hair surface; the bow moves along its push direction until BOW_SEAT_PCT % of
# its vertices are closer than BOW_GAP to the hair (touching it, a few loop tips may dip into tufts)
BOW_GAP = 0.003
BOW_SEAT_PCT = 3
BOW_SEAT_ITERS = 4
# lazos_grandes: knot over the hair at SIDE_DEG from the top (head-skin box centre, front view), SIDE_BACK behind the
# Head bone; faces outward plus SIDE_FWD forward, loops along the head outline seen from the front
# Seated by the knot (seat_knot): its back KNOT_GAP over the hair on the ray from the head centre, the bow's back plane
# tangent to the hair there (mean normal of 5 rays: +-HAIR_NORMAL_DEG, +-HAIR_NORMAL_Y), then draped: every column of
# the bow (its x, z) moves along the bow normal with the hair under it, on a FOOT_BIN grid smoothed over DRAPE_R cells
# (median, then mean: tufts poke) relative to the knot (first try: standing up 52 deg from the top, seated by
# percentile, it floated 1-3 cm off rapado; a bend by one curvature per half axis still left 2-4 cm gaps)
SIDE_DEG = 58            # above the temple (70 behind the head bone read only as an edge from the front)
SIDE_BACK = -0.03        # m: in front of the Head bone (front side of the crown), still behind the hairline
SIDE_FWD = 0.45          # forward turn of the face off the hair normal (~24 deg: the rear loop edge ~1 cm off)
KNOT_GAP = 0.002
HAIR_NORMAL_DEG = 4
HAIR_NORMAL_Y = 0.01
FOOT_BIN = 0.005         # m: drape grid cell in the bow plane (also the footprint cells of the gap report)
DRAPE_R = 2              # cells
SIDE_BACK_STYLE = {"coletas": -0.035}   # m, replaces SIDE_BACK: in front of the twin tail roots (where lazitos sit)
# lazitos on coletas: on each twin tail (chains longer than COLETA_TAIL_MIN) at COLETA_AT of its first bone, facing
# out sideways with COLETA_FWD forward and COLETA_UP up; on trenzas: on the tie, facing out of the body
COLETA_TAIL_MIN = 0.2
COLETA_AT = 0.25
COLETA_FWD = 0.4
COLETA_UP = 0.3
LAZOS_SHEET_VIEWS = ((0, "frente"), (90, "lado"), (180, "espalda"))
LAZOS_SHEET_STYLES = ("media_melena", "flequillo", "coletas", "lacio_cintura", "trenzas", "flequillo_largo")
LAZOS_CLOSE_DEG = 35      # close-up: 3/4 front


# ------------------------------------------------------------------ helpers

def head_points(meshes):
    """World positions of the head skin (the Face_00_SKIN faces). Skin weighted to Head
    was tried first: the samples weight much of the head to other bones (boxes 1.3-1.8x off)."""
    pts = []
    for o in meshes:
        me = o.data
        mats = {i for i, m in enumerate(me.materials) if m and "Face_00_SKIN" in m.name}
        vs = {v for p in me.polygons if p.material_index in mats for v in p.vertices}
        mw = o.matrix_world
        pts += [mw @ me.vertices[i].co for i in vs]
    assert len(pts) > 100, len(pts)
    return np.array(pts)


def drop_faces(obj, faces):
    """Delete the polygons of index set `faces`, loose vertices and the material slots no face uses any more."""
    me = obj.data
    bm = bmesh.new()
    bm.from_mesh(me)
    bm.faces.ensure_lookup_table()
    bmesh.ops.delete(bm, geom=[bm.faces[i] for i in faces], context="FACES")
    bmesh.ops.delete(bm, geom=[v for v in bm.verts if not v.link_faces], context="VERTS")
    bm.to_mesh(me)
    bm.free()
    used = {p.material_index for p in me.polygons}
    for i in sorted(set(range(len(me.materials))) - used, reverse=True):
        me.materials.pop(index=i)


def keep_faces(obj, keep_mat):
    keep = {i for i, m in enumerate(obj.data.materials) if keep_mat(m.name)}
    drop_faces(obj, {p.index for p in obj.data.polygons if p.material_index not in keep})


def top_weights(w):
    """Keep the MAX_INFLUENCES largest positive weights, normalised to 1 (empty -> 100% Head)."""
    top = sorted(((x, n) for n, x in w.items() if x > 0), reverse=True)[:MAX_INFLUENCES]
    tot = sum(x for x, _ in top)
    return [(n, x / tot) for x, n in top] if tot > 0 else [(HEAD, 1.0)]


def collapse_groups(obj):
    """Keep the HairJoint groups, sum every other group into Head; per vertex the
    MAX_INFLUENCES largest, normalised to 1 (no weight at all -> Head)."""
    name = {g.index: (g.name if g.name.startswith(HAIR_JOINT) else HEAD) for g in obj.vertex_groups}
    rows = []
    for v in obj.data.vertices:
        w = {}
        for g in v.groups:
            w[name[g.group]] = w.get(name[g.group], 0.0) + g.weight
        rows.append(top_weights(w))
    obj.vertex_groups.clear()
    vg = {}
    for i, row in enumerate(rows):
        for n, x in row:
            if n not in vg:
                vg[n] = obj.vertex_groups.new(name=n)
            vg[n].add([i], x, "REPLACE")


def bake_free(obj):
    """Detach a source part: world coordinates in the data, no rig or keys; groups collapsed."""
    if obj.data.shape_keys:
        obj.shape_key_clear()
    obj.data.transform(obj.matrix_world)
    obj.parent = None
    obj.matrix_world = Matrix.Identity(4)
    obj.modifiers.clear()
    collapse_groups(obj)


# ------------------------------------------------------------------ sources

GREY_REF = 95       # percentile of the opaque luminance that becomes white
# the stock VRoid hair texture (rows 71/255 at both ends, 246 in the middle) tinted any colour left a near-black
# band on the bang tips and a dark spot on the crown: rows of these styles are lifted to END_FLOOR of the brightest row
LIFT_ENDS = {"lacio_largo", "media_melena", "alborotado"}   # their long copies inherit the lifted texture
END_FLOOR = 0.75    # darkest row mean vs the brightest one (strand contrast inside a row is kept)


def pixels(img):
    px = np.empty(img.size[0] * img.size[1] * 4, np.float32)
    img.pixels.foreach_get(px)
    return px


def png(name, w, h, px, path):
    """New image written to path and packed (as pv.paint_socks): re-packing an imported one kept its old
    bytes in the FBX."""
    out = bpy.data.images.new(name, w, h, alpha=True)
    out.pixels.foreach_set(px)
    out.filepath_raw = path
    out.file_format = "PNG"
    out.save()
    out.pack()
    return out


def lift_ends(px, w, h):
    """Rows of a grey RGBA texture (flat array) whose opaque mean is under END_FLOOR of the brightest row
    are scaled up to it; returns the array."""
    px = px.reshape(h, w, 4)
    m = px[:, :, 3] > 0.5
    n = m.sum(1)
    mean = np.where(n > 0, (px[:, :, 0] * m).sum(1) / np.maximum(n, 1), 0)
    gain = np.where(n > 0, np.maximum(1.0, END_FLOOR * mean.max() / np.maximum(mean, 1e-3)), 1.0)
    px[:, :, :3] = np.clip(px[:, :, :3] * gain[:, None, None], 0, 1)
    return px.ravel()


def grey(img, tex_dir, lift=False):
    """Grey, light texture: the game tints hair by multiplying (HumanBody _Tint), so the
    samples' black, white and pink paint would ignore the chosen colour. Shading kept; lift: lift_ends."""
    w, h = img.size
    px = pixels(img).reshape(-1, 4)
    lum = px[:, :3] @ np.array([0.2126, 0.7152, 0.0722], np.float32)
    ref = np.percentile(lum[px[:, 3] > 0.5], GREY_REF)
    px[:, :3] = np.clip(lum / max(ref, 1e-3), 0, 1)[:, None]
    if lift:
        px = lift_ends(px, w, h).reshape(-1, 4)
    out = png(img.name + "_gris", w, h, px.ravel(), os.path.join(tex_dir, img.name + ".png"))
    for mat in bpy.data.materials:
        for n in (mat.node_tree.nodes if mat.node_tree else []):
            if n.type == "TEX_IMAGE" and n.image == img:
                n.image = out


def extract(style, path, hair_tex=True):
    """Import one source; return its hair (one object in the -Y build frame) and head metrics. hair_tex False
    leaves the hair textures on disk alone (accessory-only rebuild)."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.gltf(filepath=path)
    new = [o for o in bpy.data.objects if o not in before]
    arm = next(o for o in new if o.type == "ARMATURE")
    meshes = [o for o in new if o.type == "MESH" and o.data.polygons]
    head_bone = arm.matrix_world @ arm.data.bones[SRC_HEAD].head_local
    # spring bones: world rest heads (turned like the vertices below), parent joint or None for a chain root
    joints = {}
    for b in arm.data.bones:
        if b.name.startswith(HAIR_JOINT):
            par = b.parent.name if b.parent else ""
            assert par == SRC_HEAD or par.startswith(HAIR_JOINT), (style, b.name, par)
            joints[b.name] = (RZ @ (arm.matrix_world @ b.head_local), None if par == SRC_HEAD else par)
    gltf = pv.read_gltf_json(path)
    names = [n.get("name", "") for n in gltf["nodes"]]
    assert set(joints) == {n for n in names if n.startswith(HAIR_JOINT)}, (style, "bone names differ from the file")
    springs = []
    for g in gltf.get("extensions", {}).get("VRM", {}).get("secondaryAnimation", {}).get("boneGroups", []):
        roots = [names[i] for i in g["bones"] if names[i].startswith(HAIR_JOINT)]  # Bust, Skirt, Hood... ignored
        if roots:
            springs.append(dict(g, roots=roots))
    pts = head_points(meshes)
    parts = []
    for o in meshes:
        names = [m.name for m in o.data.materials if m]
        if names and all("HAIR" in n for n in names):          # Hair001
            parts.append(o)
        elif any("HAIR" in n for n in names):                   # body with the HairBack cap
            cap = o.copy()
            cap.data = o.data.copy()
            bpy.context.scene.collection.objects.link(cap)
            keep_faces(cap, lambda n: "HAIR" in n)
            parts.append(cap)
    assert parts, (style, [o.name for o in meshes])
    for o in parts:
        bake_free(o)
    for o in bpy.context.scene.objects:
        o.select_set(o in parts)
    bpy.context.view_layer.objects.active = parts[0]
    if len(parts) > 1:
        bpy.ops.object.join()
    hair = parts[0]
    hair.name = hair.data.name = "src_" + style
    hair.data.transform(RZ)
    for o in new:
        if o not in parts and o.name in bpy.data.objects:
            bpy.data.objects.remove(o)
    # materials and textures named after the style (one texture per material)
    seen = {}
    for i, mat in enumerate(hair.data.materials):
        mat = mat.copy()
        hair.data.materials[i] = mat
        tail = "gorro" if "HairBack" in mat.name else "pelo" + re.sub(r"\.\d+$", "", mat.name.split("HAIR", 1)[1])
        mat.name = "%s_%s" % (style, tail)
        pv.to_principled(mat)
        img = pv.base_image(mat)
        if img.name not in seen.values():
            seen[mat.name] = img.name = mat.name
    adornos = {}
    for aid, spec in ADORNOS.items():
        if spec[2] == style:
            adornos[aid], gone = cut_adorno(aid, hair, joints)
            joints = {n: v for n, v in joints.items() if n not in gone}
            springs = [dict(g, roots=[r for r in g["roots"] if r not in gone]) for g in springs]
            springs = [g for g in springs if g["roots"]]
    tex_dir = os.path.join(TEX, style)
    os.makedirs(tex_dir, exist_ok=True)
    used = {pv.base_image(m).name for m in hair.data.materials} if hair_tex else set()
    for name in seen.values():
        if name in used:
            grey(bpy.data.images[name], tex_dir, style in LIFT_ENDS)
    if hair_tex:
        pv.save_textures(hair, tex_dir)
    pts = np.array([RZ @ Vector(p) for p in pts])
    return dict(obj=hair, head=RZ @ head_bone, lo=pts.min(0), hi=pts.max(0), joints=joints, springs=springs,
                adornos=adornos)


def cut_adorno(aid, hair, joints):
    """Move the faces of accessory aid out of hair into its own object (materials named after the accessory,
    original colour textures written to ADORNOS_OUT/<aid>/). Returns it and the hair joints it took along."""
    _, _, style, tail, whole = ADORNOS[aid]
    me = hair.data
    mi = next(i for i, m in enumerate(me.materials) if m.name == "%s_%s" % (style, tail))
    faces = {p.index for p in me.polygons if p.material_index == mi}
    gone = set()
    if whole:
        chains = chains_of(joints)
        root_of = {n: r for r, c in chains.items() for n in c}
        gname = {g.index: g.name for g in hair.vertex_groups}
        lab = island_labels(me)
        isl = {}                                   # island -> spring chains weighting it
        for v in me.vertices:
            s = isl.setdefault(lab[v.index], set())
            s.update(root_of[gname[g.group]] for g in v.groups if gname[g.group] in root_of)
        mine = set().union(*(isl[lab[v]] for f in faces for v in me.polygons[f].vertices))
        take = {L for L, s in isl.items() if s and s <= mine}
        faces |= {p.index for p in me.polygons if lab[p.vertices[0]] in take}
        gone = {n for r in mine for n in chains[r]}
    acc = hair.copy()
    acc.data = me.copy()
    bpy.context.scene.collection.objects.link(acc)
    acc.name = acc.data.name = "src_adorno_" + aid
    drop_faces(acc, {p.index for p in me.polygons} - faces)
    drop_faces(hair, faces)
    left = [hair.vertex_groups[n] for n in gone if n in hair.vertex_groups]
    assert not any(g.group in {x.index for x in left} for v in me.vertices for g in v.groups), (aid, "hair on its chains")
    for g in left:
        hair.vertex_groups.remove(g)
    acc.vertex_groups.clear()
    if whole:
        acc.vertex_groups.new(name=HEAD).add(range(len(acc.data.vertices)), 1.0, "REPLACE")
    else:
        kd = KDTree(len(me.vertices))
        for i, v in enumerate(me.vertices):
            kd.insert(v.co, i)
        kd.balance()
        hname = {g.index: g.name for g in hair.vertex_groups}
        lab = island_labels(acc.data)
        by_isl = {}
        for v in acc.data.vertices:
            sums, verts = by_isl.setdefault(int(lab[v.index]), ({}, []))
            verts.append(v.index)
            _, idx, _ = kd.find(v.co)
            for g in me.vertices[idx].groups:
                if g.weight > 0:
                    n = hname[g.group]
                    sums[n] = sums.get(n, 0.0) + g.weight
        vg = {}
        for sums, verts in by_isl.values():
            n_verts = len(verts)
            for n, x in top_weights({n: s / n_verts for n, s in sums.items()}):
                if n not in vg:
                    vg[n] = acc.vertex_groups.new(name=n)
                vg[n].add(verts, x, "REPLACE")
    tex_dir = os.path.join(ADORNOS_OUT, aid)
    os.makedirs(tex_dir, exist_ok=True)
    for i, mat in enumerate(acc.data.materials):
        name = aid if mat.name.endswith(tail) else aid + mat.name[len(style):]
        mat = mat.copy()
        mat.name = name
        acc.data.materials[i] = mat
        tex = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
        tex.image = png(name, *tex.image.size, pixels(tex.image), os.path.join(tex_dir, name + ".png"))
    return acc, gone


def target(sex):
    """Our body from humano_X.blend (build frame, -Y), appended under its own names."""
    path = os.path.join(pv.OUT, "humano_%s.blend" % sex)
    names = ["humano_" + sex, "humano_%s_rig" % sex]
    with bpy.data.libraries.load(path) as (src, dst):
        dst.objects = names
    for o in dst.objects:
        bpy.context.scene.collection.objects.link(o)
    body, rig = dst.objects
    head = rig.matrix_world @ rig.data.bones[HEAD].head_local
    pts = head_points([body])
    neck = (rig.matrix_world @ rig.data.bones["Neck"].head_local).z
    return dict(body=body, rig=rig, head=head, lo=pts.min(0), hi=pts.max(0), neck=neck)


def add_joints(rig, joints):
    """Hair joints as deform bones of rig (world heads): tail on the first child joint, a leaf
    continues its parent's direction by the same length; chain roots hang from Head, not connected."""
    inv = rig.matrix_world.inverted()
    kids = {}
    for n, (_, par) in joints.items():
        if par:
            kids.setdefault(par, []).append(n)
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    eb = rig.data.edit_bones
    for n in joints:
        eb.new(n)
    for n, (p, par) in joints.items():
        if n in kids:
            tail = joints[kids[n][0]][0]
        elif par:
            tail = p + (p - joints[par][0])
        else:
            tail = p
        if (tail - p).length < MIN_BONE:
            tail = p + Vector((0, 0, -MIN_BONE))
        b = eb[n]
        b.head, b.tail = inv @ p, inv @ tail
        b.parent = eb[par] if par else eb[HEAD]
        b.use_connect = False
        b.use_deform = True
    bpy.ops.object.mode_set(mode="OBJECT")
    missing = [n for n in joints if n not in rig.data.bones]
    assert not missing, ("bone names truncated or suffixed", missing[:3])


def write_springs(style, sex, springs, k, extra=()):
    """Spring settings of the hair groups for Unity; radii in our scale. extra: groups already in that format."""
    km = float(np.mean(k))
    groups = [dict(stiffness=g["stiffiness"], gravityPower=g["gravityPower"], gravityDir=g["gravityDir"],
                   drag=g["dragForce"], hitRadius=round(g["hitRadius"] * km, 5), roots=g["roots"]) for g in springs]
    groups += list(extra)
    with open(os.path.join(TEX, style, "resortes_%s.json" % sex), "w", encoding="utf-8") as f:
        json.dump(dict(scale=round(km, 3), groups=groups), f, indent=1)


# ------------------------------------------------------------------ long variants

def variant_source(style, base, src):
    """Copy of a base source (same frame, joints and springs) with its own materials and textures:
    Unity looks the textures up in pelos/<style>/ by material name."""
    hair = src["obj"].copy()
    hair.data = src["obj"].data.copy()
    bpy.context.scene.collection.objects.link(hair)
    hair.name = hair.data.name = "src_" + style
    tex_dir = os.path.join(TEX, style)
    os.makedirs(tex_dir, exist_ok=True)
    imgs = {}
    for i, mat in enumerate(hair.data.materials):
        mat = mat.copy()
        mat.name = style + re.sub(r"\.\d+$", "", mat.name[len(base):])   # the copy's .001 broke Unity's texture lookup
        hair.data.materials[i] = mat
        for n in mat.node_tree.nodes:
            if n.type != "TEX_IMAGE" or not n.image:
                continue
            img = n.image
            if img.name not in imgs:
                stem = os.path.splitext(os.path.basename(img.filepath_raw))[0]
                assert stem.startswith(base), (style, stem)
                stem = style + stem[len(base):]
                imgs[img.name] = png(stem + "_gris", *img.size, pixels(img), os.path.join(tex_dir, stem + ".png"))
            n.image = imgs[img.name]
    return dict(src, obj=hair)


def chains_of(joints):
    """Chain root -> joint names from root to tip (VRoid hair chains do not branch)."""
    kids = {}
    for n, (_, par) in joints.items():
        if par:
            kids.setdefault(par, []).append(n)
    out = {}
    for n, (_, par) in joints.items():
        if par is None:
            c = [n]
            while c[-1] in kids:
                assert len(kids[c[-1]]) == 1, ("branching hair chain", c[-1])
                c.append(kids[c[-1]][0])
            out[n] = c
    return out


def island_labels(me):
    """Connected part (hair card) of every vertex: min-label propagation over the edges."""
    e = np.empty(len(me.edges) * 2, np.int64)
    me.edges.foreach_get("vertices", e)
    e = e.reshape(-1, 2)
    lab = np.arange(len(me.vertices))
    while True:
        m = np.minimum(lab[e[:, 0]], lab[e[:, 1]])
        new = lab.copy()
        np.minimum.at(new, e[:, 0], m)
        np.minimum.at(new, e[:, 1], m)
        new = new[new]
        if (new == lab).all():
            return lab
        lab = new


def smoothstep(x):
    x = np.clip(x, 0, 1)
    return x * x * (3 - 2 * x)


def ramp_integral(d, b):
    """Integral of smoothstep(d / b) clamped to 1: the extra stretch builds up without a kink."""
    u = np.clip(d / b, 0, 1)
    return np.where(d < b, b * (u ** 3 - u ** 4 / 2), b / 2 + (d - b))


def body_bvh(body):
    me = body.data
    mw = body.matrix_world
    bvh = BVHTree.FromPolygons([mw @ v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    loc, nrm, _, _ = bvh.ray_cast(Vector((0, 1, 1.2)), -BACK)
    assert loc is not None and nrm.y > 0, "body normals do not face out"
    return bvh


def push_out(bvh, p):
    """Point inside the body, or closer than BACK_GAP behind it, moved straight back to BACK_GAP behind it."""
    loc, nrm, _, _ = bvh.ray_cast(p, BACK)
    if loc is None or nrm.y <= 0:                     # nothing behind it, or it is in front of the body
        loc, nrm, _, _ = bvh.ray_cast(p, -BACK, BACK_GAP)
        if loc is None or nrm.y <= 0:
            return p
    return Vector((p.x, loc.y + BACK_GAP, p.z))


def grow(hair, joints, tgt, spec):
    """Grow the back and side cards of a fitted hair (build frame, -Y front) down to a body bone: whole
    cards (islands) of the chosen chains are stretched in height below a start line by one smooth map,
    so neighbouring cards keep their layering; the grown part is moved behind the body surface; the
    chain joints follow and NEW_JOINTS joints are added under each tip, the grown part weighted on them."""
    _, bone, start, *opt = spec
    opt = opt[0] if opt else {}
    lo, hi = tgt["lo"], tgt["hi"]
    hh = hi[2] - lo[2]
    rig = tgt["rig"]
    z_end = (rig.matrix_world @ rig.data.bones[bone].head_local).z
    z0 = lo[2] + start * hh
    chains = chains_of(joints)
    y_back = lo[1] + opt.get("grow_back", GROW_BACK) * (hi[1] - lo[1])
    grown = {r: c for r, c in chains.items() if joints[r][0].y >= y_back
             and joints[c[-1]][0].z < joints[r][0].z < lo[2] + opt.get("root_max", GROW_ROOT_MAX) * hh}
    root_of = {n: r for r, c in chains.items() for n in c}
    me = hair.data
    gname = {g.index: g.name for g in hair.vertex_groups}
    dom = np.array([root_of.get(gname[max(v.groups, key=lambda g: g.weight).group], "") if v.groups else ""
                    for v in me.vertices], dtype=object)
    lab = island_labels(me)
    cap = {i for i, m in enumerate(me.materials) if m.name.endswith("_gorro")}
    cap_lab = {lab[v] for p in me.polygons if p.material_index in cap for v in p.vertices}
    owner = {}                                        # island -> chain root (most of its chain-weighted vertices)
    for L in set(lab.tolist()) - cap_lab:
        roots = [r for r in dom[lab == L] if r]
        if roots:
            r = max(set(roots), key=roots.count)
            if r in grown:
                owner[L] = r
    vchain = np.array([owner.get(L, "") for L in lab], dtype=object)
    sel = vchain != ""
    co = np.empty(len(me.vertices) * 3, np.float32)
    me.vertices.foreach_get("co", co)
    co = co.reshape(-1, 3).astype(np.float64)
    d_low = z0 - co[sel, 2].min()
    depth = z0 - z_end
    assert depth > d_low, ("target above the hair already", depth, d_low)
    if opt.get("tip"):
        # stretch rate smoothstep up from the start line, back down to 0 at the tip zone: tips only translate
        win = (1 - opt["tip"]) * d_low
        b, c_fall = GROW_BLEND * win, TIP_BLEND * win
        u = np.linspace(0, d_low, RAMP_SAMPLES)
        g = smoothstep(u / b) * (1 - smoothstep((u - (win - c_fall)) / c_fall))
        G = np.concatenate(([0.0], np.cumsum((g[1:] + g[:-1]) / 2 * np.diff(u))))

        def extra(d):
            return np.interp(d, u, G)
        k1 = (depth - d_low) / G[-1]
        d_rigid = win + k1 * G[-1]                     # mapped depth where the rigid tip zone starts
    else:
        b = GROW_BLEND * d_low

        def extra(d):
            return ramp_integral(d, b)
        k1 = (depth - d_low) / float(ramp_integral(np.array(d_low), b))
        d_rigid = depth

    def fz(z):
        d = np.maximum(0.0, z0 - z)
        return z0 - (d + k1 * extra(d))

    bvh = body_bvh(tgt["body"])
    moved = sel & (co[:, 2] < z0)
    rest = co.copy()
    co[moved, 2] = fz(co[moved, 2])
    for L in owner:
        m = moved & (lab == L)
        if not m.any():
            continue
        if opt.get("ragged"):
            # per-card end offset, eased in down to the tip zone (moved rigidly below it); seeded by the card's
            # rest centroid in head-box units, so both sexes get the same pattern
            key = "%.2f %.2f %.2f" % tuple((rest[lab == L].mean(0) - lo) / (hi - lo))
            off = opt["ragged"] * (2 * zlib.crc32(key.encode()) / 2 ** 32 - 1)
            co[m, 2] -= off * smoothstep((z0 - co[m, 2]) / d_rigid)
        if opt.get("pinch"):
            # width towards the card's own centre line (mean x, y per height bin), down to pinch at its end
            z = co[m, 2]
            z_lo = z.min()
            edges = np.linspace(z_lo, z0, PINCH_BINS + 1)
            idx = np.clip(np.digitize(z, edges) - 1, 0, PINCH_BINS - 1)
            n = np.bincount(idx, minlength=PINCH_BINS)
            full = n > 0
            mid = ((edges[:-1] + edges[1:]) / 2)[full]
            z_p = z_lo + opt.get("pinch_len", 1.0) * (z0 - z_lo)   # taper starts here
            f = 1 - (1 - opt["pinch"]) * smoothstep((z_p - z) / (z_p - z_lo))
            for ax in (0, 1):
                cen = (np.bincount(idx, co[m, ax], PINCH_BINS)[full] / n[full])
                c_z = np.interp(z, mid, cen)
                co[m, ax] = c_z + (co[m, ax] - c_z) * f
    pushed = 0
    for i in np.nonzero(moved)[0]:
        p = Vector(co[i])
        q = push_out(bvh, p)
        if q is not p:
            co[i] = q
            pushed += 1
    me.vertices.foreach_set("co", co.astype(np.float32).ravel())
    me.update()
    out = dict(joints)
    added = 0
    for r, c in grown.items():
        for n in c:
            p, par = joints[n]
            if p.z < z0:
                out[n] = (push_out(bvh, Vector((p.x, p.y, float(fz(np.array(p.z)))))), par)
        mine = vchain == r
        if not mine.any():
            continue
        # redistribute: joints from the first one under the start line on (never the root) are placed again
        cut = next((i for i in range(1, len(c)) if joints[c[i]][0].z < z0), len(c)) if opt.get("redistribute") \
            else len(c)
        keep, spread = c[:cut], c[cut:] + ["%s_L%d" % (c[-1], j) for j in range(1, NEW_JOINTS + 1)]
        tip = out[keep[-1]][0]
        end = co[mine, 2].min()
        step = (tip.z - end) / (len(spread) + 1)
        if step < MIN_BONE:
            continue
        heads = [out[n][0] for n in keep[-2:]]        # last kept joint's parent (if any) and that joint
        names = keep[-2:]
        prev = keep[-1]
        for j, name in enumerate(spread, 1):
            z = tip.z - j * step
            near = mine & (np.abs(co[:, 2] - z) < step / 2)
            xy = co[near, :2].mean(0) if near.any() else (heads[-1].x, heads[-1].y)
            out[name] = (Vector((xy[0], xy[1], z)), prev)
            heads.append(out[name][0])
            names.append(name)
            prev = name
            added += name not in joints
        # tent weights along the chain by height, from the old tip down (bone centres between heads)
        hz = [h.z for h in heads]
        cen = [(hz[i] + hz[i + 1]) / 2 for i in range(len(hz) - 1)] + [hz[-1] - step / 2]
        vgs = {n: hair.vertex_groups.get(n) or hair.vertex_groups.new(name=n) for n in names}
        for i in np.nonzero(mine & (co[:, 2] < tip.z))[0]:
            z = co[i, 2]
            if z <= cen[-1]:
                row = [(names[-1], 1.0)]
            elif z >= cen[0]:                         # a chain of one joint: no parent above the tip
                row = [(names[0], 1.0)]
            else:
                j = next(j for j in range(len(cen) - 1) if cen[j] >= z >= cen[j + 1])
                t = (z - cen[j + 1]) / (cen[j] - cen[j + 1])
                row = [(names[j], t), (names[j + 1], 1 - t)]
            for g in list(me.vertices[i].groups):
                hair.vertex_groups[g.group].remove([int(i)])
            for n, w in row:
                if w > 0:
                    vgs[n].add([int(i)], w, "REPLACE")
    return out, dict(stretch=round(1 + k1, 2), chains=len(grown), moved=int(moved.sum()), pushed=pushed,
                     joints_added=added)


# ------------------------------------------------------------------ braided variants

def base_of(style):
    return (LONG[style][0] if style in LONG else BRAIDED[style]["base"] if style in BRAIDED
            else SIDE_TAILS[style]["base"] if style in SIDE_TAILS else CROWNS[style]["base"] if style in CROWNS else style)


def resample(c, n):
    """n points evenly spaced by arc length along polyline c."""
    s = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))))
    u = np.linspace(0, s[-1], n)
    return np.stack([np.interp(u, s, c[:, a]) for a in range(3)], 1)


def catmull(pts, n):
    """n points evenly spaced along a uniform Catmull-Rom spline through pts."""
    P = np.vstack([pts[:1], pts, pts[-1:]])
    t = np.linspace(0, 1, 60, endpoint=False)[:, None]
    seg = [0.5 * (2 * P[i + 1] + (P[i + 2] - P[i]) * t + (2 * P[i] - 5 * P[i + 1] + 4 * P[i + 2] - P[i + 3]) * t ** 2
                  + (3 * P[i + 1] - P[i] - 3 * P[i + 2] + P[i + 3]) * t ** 3) for i in range(len(pts) - 1)]
    return resample(np.vstack(seg + [pts[-1:]]), n)


def push_clear(bvh, spheres, p, need):
    """p moved out of the body to at least need from its surface (nearest face) and out of the spheres
    ((centre, radius) grown by need - BRAID_GAP + BRAID_HIT is the caller's business); returns it and whether it moved."""
    p = Vector(p)
    loc, nrm, _, d = bvh.find_nearest(p)
    moved = False
    if (p - loc).dot(nrm) < 0 or d < need:
        p = loc + nrm * need
        moved = True
    for c, r in spheres:
        if (p - c).length < r:
            p = c + (p - c).normalized() * r
            moved = True
    return p, moved


def clear_path(bvh, spheres, c, need, iters=12):
    """Path pushed clear (push_clear, per point need) and lightly smoothed, repeated; a last push without smoothing."""
    for _ in range(iters):
        moved = 0
        for i in range(len(c)):
            q, m = push_clear(bvh, spheres, c[i], need[i])
            c[i] = q
            moved += m
        if not moved:
            break
        c[1:-1] = (c[:-2] + 2 * c[1:-1] + c[2:]) / 4
    for i in range(len(c)):
        c[i] = push_clear(bvh, spheres, c[i], need[i])[0]
    return c


def spring_spheres(tgt, km):
    """The game's spring colliders (HairSpring.BuildColliders, rest pose, build frame: up +Z, back +Y) grown by
    BRAID_HIT: (centre, radius)."""
    rig = tgt["rig"]

    def at(b):
        return rig.matrix_world @ rig.data.bones[b].head_local
    up, back = Vector((0, 0, 1)), BACK
    out = [(at("Head") + (up * 0.10 + back * 0.013) * km, 0.100 * km), (at("Neck") + up * 0.028 * km, 0.050 * km),
           (at("UpperChest"), 0.100 * km), (at("Spine"), 0.120 * km)]
    for sx in (1, -1):
        out.append((at("UpperChest") + (Vector((sx * 0.05, 0, 0)) + up * 0.06 + back * 0.03) * km, 0.070 * km))
    for side in ("Left", "Right"):
        a, b = at(side + "UpperArm"), at(side + "LowerArm")
        out += [(a + (b - a) * f, 0.050 * km) for f in (0.0, 0.4, 0.8)]
    return [(c, r + BRAID_HIT) for c, r in out]


def tube(bm, rows, c, wdir, rw, rd, v, u0, band, uvl, mi, row_of, sides):
    """Closed tube (open ends) along centre line c, flattened section rw x rd with its wide axis toward wdir;
    UV: U ping-pongs u0..u0+band around the section (no seam), V per ring. row_of(i): weights of ring i's vertices."""
    tau = np.gradient(c, axis=0)
    tau /= np.linalg.norm(tau, axis=1)[:, None]
    th = 2 * np.pi * np.arange(sides) / sides
    us = u0 + band * (1 - np.abs(2 * np.arange(sides + 1) / sides - 1))
    rings = []
    for i in range(len(c)):
        a = wdir[i] - tau[i] * wdir[i].dot(tau[i])
        a /= np.linalg.norm(a)
        b = np.cross(tau[i], a)
        row = row_of(i)
        ring = []
        for x in th:
            ring.append(bm.verts.new(c[i] + rw[i] * math.cos(x) * a + rd[i] * math.sin(x) * b))
            rows.append(row)
        rings.append(ring)
    for i in range(len(c) - 1):
        for j in range(sides):
            f = bm.faces.new((rings[i][j], rings[i][(j + 1) % sides], rings[i + 1][(j + 1) % sides], rings[i + 1][j]))
            for lp, (ii, jj) in zip(f.loops, ((i, j), (i, j + 1), (i + 1, j + 1), (i + 1, j))):
                lp[uvl].uv = (us[jj], v[ii])
            f.material_index = mi
            f.smooth = True
    return rings


def braid_side(sx, tgt, bvh, spheres, w_need):
    """Guide of one braid (sx +1 = the character's left, +X): centre line, its frame and arc length."""
    rig = tgt["rig"]
    lo, hi = tgt["lo"], tgt["hi"]
    hx, hh = hi[0], hi[2] - lo[2]

    def bz(b):
        return (rig.matrix_world @ rig.data.bones[b].head_local).z
    head = tgt["head"]
    z_tie = bz("UpperChest") - BRAID_TIE_Z * (bz("UpperChest") - bz("Chest"))
    zs = (lo[2] + BRAID_ROOT_Z * hh, tgt["neck"], bz("LeftShoulder"), (bz("LeftShoulder") + z_tie) / 2, z_tie)
    pts = []
    for i, (fx, z) in enumerate(zip(BRAID_X, zs)):
        x = sx * fx * hx
        if i == 0:
            y = head.y + BRAID_ROOT_BACK
        elif i == 1:
            y = head.y
        else:
            hit = bvh.ray_cast(Vector((x, -1, z)), BACK)[0]
            y = (hit.y if hit else head.y) - w_need(1.0)
        pts.append((x, y, z))
    n = 200
    c = catmull(np.array(pts), n)
    c = clear_path(bvh, spheres, c, [w_need(i / (n - 1)) for i in range(n)])
    c = resample(c, n)
    s = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))))
    T = np.gradient(c, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    D = []
    for p in c:
        loc = bvh.find_nearest(Vector(p))[0]
        D.append(np.array(Vector(p) - loc))
    D = np.array(D)
    for _ in range(20):                                  # smooth the outward axis (no sudden twist)
        D[1:-1] = (D[:-2] + 2 * D[1:-1] + D[2:]) / 4
    D -= T * (D * T).sum(1)[:, None]
    D /= np.linalg.norm(D, axis=1)[:, None]
    W = np.cross(D, T)
    return c, T, D, W, s


def strands(bm, rows, uvl, mi, c, s, W, D, w0, w1, s_end, over, row_at):
    """The three interleaved strands of a braid along centre line c (arc length s, across axis W, through axis D),
    width w0 to w1 (linear to s_end), run on `over` past it, gathered and tapered over BRAID_END at both ends;
    row_at(arc length): weights of a ring."""
    # strands: ring arc lengths, phase t(s) = 2pi * integral ds / (BRAID_PERIOD * width)
    n_rings = int(math.ceil(s_end / (BRAID_PERIOD * (w0 + w1) / 2) * BRAID_RINGS)) + 1
    sr = np.linspace(0, s_end + over, n_rings)
    f = np.clip(sr / s_end, 0, 1)
    w = w0 + (w1 - w0) * f
    dense = np.linspace(0, sr[-1], 4000)
    wd = w0 + (w1 - w0) * np.clip(dense / s_end, 0, 1)
    ph = np.concatenate(([0], np.cumsum(np.diff(dense) / (BRAID_PERIOD * wd[1:]))))
    t = 2 * np.pi * np.interp(sr, dense, ph)
    gather = np.minimum(smoothstep(sr / BRAID_END), smoothstep((s_end - sr) / BRAID_END))
    g = BRAID_GATHER + (1 - BRAID_GATHER) * gather
    taper = 0.45 + 0.55 * gather
    C = np.stack([np.interp(sr, s, c[:, a]) for a in range(3)], 1)
    Wr = np.stack([np.interp(sr, s, W[:, a]) for a in range(3)], 1)
    Dr = np.stack([np.interp(sr, s, D[:, a]) for a in range(3)], 1)
    for kk in range(3):
        phi = t + 2 * np.pi * kk / 3
        cc = C + Wr * (BRAID_SWAY * w * g * np.sin(phi))[:, None] + Dr * (BRAID_DEPTH * w * g * np.sin(2 * phi))[:, None]
        v = 0.5 - 0.36 * (1 - np.sin(2 * phi)) / 2      # bright on top of a stitch, the lifted dark rows under
        tube(bm, rows, cc, Wr, STRAND_W * w * taper, STRAND_D * w * taper, v, 0.08 + 0.3 * kk, 0.18, uvl, mi,
             lambda i: row_at(sr[i]), BRAID_SIDES)


def braid(hair, joints, tgt, spec, k):
    """Two 3-strand braids added to the fitted hair (build frame) on its hair material: strands interleaved over and
    under (phases 2pi/3 apart, side-to-side at one frequency and front-back at twice it) along a guide kept clear of
    the body and the spring colliders, each with BRAID_JOINTS joints (root under Head) weighted smoothly along it, a
    flared tuft under the tie; the ties go to their own object (accessory spec['tie'], weighted on the last joint).
    Returns the joints, info, the tie object and the spring group."""
    me = hair.data
    mi = next(i for i, m in enumerate(me.materials) if m.name.endswith("_pelo_01"))
    old = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    bvh = body_bvh(tgt["body"])
    km = float(np.mean(k))
    spheres = spring_spheres(tgt, km)
    w0, w1 = BRAID_W
    half_depth = BRAID_DEPTH + STRAND_D

    def w_need(f):                                       # guide clearance at fraction f of the braid
        return half_depth * (w0 + (w1 - w0) * f) + BRAID_GAP
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    n0 = len(bm.verts)
    rows = []
    tie_bm = bmesh.new()
    tie_uv = tie_bm.loops.layers.uv.new("UVMap")
    tie_rows = []
    out = dict(joints)
    roots, info = [], {}
    for side, sx in (("L", 1), ("R", -1)):
        c, T, D, W, s = braid_side(sx, tgt, bvh, spheres, w_need)
        s_tie = s[-1]
        names = ["%strenza_%s_%d" % (HAIR_JOINT, side, i) for i in range(BRAID_JOINTS)]
        sj = np.linspace(0, s_tie, BRAID_JOINTS)
        for i, n in enumerate(names):
            out[n] = (Vector([np.interp(sj[i], s, c[:, a]) for a in range(3)]), names[i - 1] if i else None)
        roots.append(names[0])
        # tent weights: Head at the root, then each bone's centre, the last joint at the tie and below
        wn = [HEAD] + names
        wc = np.concatenate(([0.0], (sj[:-1] + sj[1:]) / 2, [s_tie]))

        def row_at(x):
            if x >= wc[-1]:
                return [(wn[-1], 1.0)]
            j = max(0, int(np.searchsorted(wc, x, side="right")) - 1)
            t = (x - wc[j]) / (wc[j + 1] - wc[j])
            return [(wn[j], 1 - t), (wn[j + 1], t)]
        strands(bm, rows, uvl, mi, c, s, W, D, w0, w1, s_tie, 0.003, row_at)   # the strand ends hide inside the tie
        # tie: elliptical band around the gathered strands
        ct, tt, dt, wt = c[-1], T[-1], D[-1], W[-1]
        bundle = (BRAID_SWAY * BRAID_GATHER + STRAND_W * 0.45) * w1
        R = bundle + TIE_BAND[1] / 2 - TIE_SQUEEZE
        last = [(names[-1], 1.0)]
        rings = []
        for i in range(TIE_SEGS):
            a = 2 * math.pi * i / TIE_SEGS
            rad = wt * math.cos(a) + dt * math.sin(a)
            rings.append([tie_bm.verts.new(ct + rad * (R + TIE_BAND[1] / 2 * math.cos(b)) + tt * (TIE_BAND[0] / 2 * math.sin(b)))
                          for b in (2 * math.pi * j / BRAID_SIDES for j in range(BRAID_SIDES))])
            tie_rows += [last] * BRAID_SIDES
        for i in range(TIE_SEGS):
            for j in range(BRAID_SIDES):
                q = (rings[i][j], rings[(i + 1) % TIE_SEGS][j], rings[(i + 1) % TIE_SEGS][(j + 1) % BRAID_SIDES],
                     rings[i][(j + 1) % BRAID_SIDES])
                fc = tie_bm.faces.new(q)
                fc.smooth = True
                for lp in fc.loops:
                    lp[tie_uv].uv = (0.5, 0.5)
        # tuft: locks from inside the tie, flaring out then down to points
        u = np.linspace(0, 1, 14)
        for j, L in enumerate(TUFT_LEN):
            a = 2 * math.pi * j / len(TUFT_LEN)
            rad = wt * math.cos(a) + 0.7 * dt * math.sin(a)
            tang = -wt * math.sin(a) + dt * math.cos(a)        # the card's wide side goes around the tuft
            fl = TUFT_FLARE * (1.0 if j % 2 == 0 else TUFT_INNER)
            off = 0.002 + fl * smoothstep(u / 0.4) - 0.3 * fl * smoothstep((u - 0.5) / 0.5)
            lc = ct - tt * 0.004 + tt * (u * L)[:, None] + rad * off[:, None]
            r = TUFT_R * (1 - smoothstep((u - 0.2) / 0.8)) ** 0.7 + 0.0004
            lc = clear_path(bvh, [], lc, TUFT_FLAT * r + BRAID_GAP)
            tube(bm, rows, lc, np.repeat(tang[None, :], len(u), 0), r, TUFT_FLAT * r, 0.5 + 0.36 * u,
                 0.05 + 0.07 * j, 0.08, uvl, mi, lambda i: last, TUFT_SIDES)
        info["braid_%s_cm" % side] = round(float(s_tie) * 100, 1)
        info.setdefault("ties", {})[side] = tuple(Vector(x) for x in (ct, tt, dt, wt))   # lazitos sit on it
    # rest checks: braid vertices off the body by BRAID_GAP (stragglers pushed out), no face crossing the base hair
    stray = 0
    bm.verts.index_update()
    for vt in list(bm.verts)[n0:]:
        loc, nrm, _, d = bvh.find_nearest(vt.co)
        if (vt.co - loc).dot(nrm) < 0 or d < BRAID_GAP * 0.5:
            vt.co = loc + nrm * BRAID_GAP
            stray += 1
    tris = [tuple(v.index for v in f.verts) for f in bm.faces if f.verts[0].index >= n0]
    pairs = old.overlap(BVHTree.FromPolygons([v.co for v in bm.verts], tris))
    info["crossing_hair_faces"] = len(pairs)
    # crossings by material of the old hair: the scalp cap (gorro) sits under the bob and hides them, the cards do not
    info["crossing_by_material"] = {}
    for oi, _ in pairs:
        mname = me.materials[me.polygons[oi].material_index].name
        info["crossing_by_material"][mname] = info["crossing_by_material"].get(mname, 0) + 1
    info["pushed_verts"] = stray
    bm.to_mesh(me)
    bm.free()
    # vertex colour, red 0 on the braids and tufts: the game's angel ring (AnimeToon _ShineMask) skips them, the crossed
    # strands streaked it (author, 2026-11-23); only braided hairs carry colours, the others keep the ring everywhere
    col = me.color_attributes.new("brillo", "BYTE_COLOR", "POINT")
    rgba = np.ones((len(me.vertices), 4), dtype=np.float32)
    rgba[n0:, :3] = 0.0
    col.data.foreach_set("color", rgba.ravel())
    me.color_attributes.active_color = col
    vg = {}
    for i, row in enumerate(rows):
        for n, x in row:
            if x > 0:
                if n not in vg:
                    vg[n] = hair.vertex_groups.get(n) or hair.vertex_groups.new(name=n)
                vg[n].add([n0 + i], x, "REPLACE")
    # tie object
    tid = spec["tie"]
    tme = bpy.data.meshes.new("src_adorno_" + tid)
    tie_bm.to_mesh(tme)
    tie_bm.free()
    tie = bpy.data.objects.new("adorno_%s" % tid, tme)
    bpy.context.scene.collection.objects.link(tie)
    for v in tme.vertices:
        loc, nrm, _, d = bvh.find_nearest(v.co)
        assert (v.co - loc).dot(nrm) > 0 and d > BRAID_GAP * 0.5, (tid, "tie in the body", tuple(v.co))
    for i, row in enumerate(tie_rows):
        for n, x in row:
            (tie.vertex_groups.get(n) or tie.vertex_groups.new(name=n)).add([i], x, "REPLACE")
    mat = bpy.data.materials.get(tid)                   # one per build: a second one came out as gomitas.001
    if mat is None:
        tex_dir = os.path.join(ADORNOS_OUT, tid)
        os.makedirs(tex_dir, exist_ok=True)
        px = np.ones((4, 4, 4), np.float32)
        px[:, :, :3] = BRAID_TIES[tid][2]
        mat = bpy.data.materials.new(tid)
        nt = mat.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        tx = nt.nodes.new("ShaderNodeTexImage")
        tx.image = png(tid, 4, 4, px.ravel(), os.path.join(tex_dir, tid + ".png"))
        nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"])
        bsdf.inputs["Roughness"].default_value = 0.35
    tme.materials.append(mat)
    info["joints_added"] = 2 * BRAID_JOINTS
    group = dict(BRAID_SPRING, hitRadius=BRAID_HIT, roots=roots)
    return out, info, tie, group


# ------------------------------------------------------------------ side tail variants

def tail_material(style, tsrc, hair):
    """Copy of the tail source's hair material, <style>_coleta, its greyed texture copied to pelos/<style>/ with the
    ends lifted (lift_ends) and scaled to the median opaque grey of the hair's own _pelo_01 texture: greyed alone it
    came out darker, so the tails tinted darker than the hair."""
    def tex_of(obj):
        mats = [m for m in obj.data.materials if m.name.endswith("_pelo_01")]
        assert len(mats) == 1, (style, [m.name for m in obj.data.materials])
        return mats[0], next(n for n in mats[0].node_tree.nodes if n.type == "TEX_IMAGE").image

    def median_grey(px):
        px = px.reshape(-1, 4)
        return float(np.median(px[px[:, 3] > 0.5, 0]))
    src_mat, img = tex_of(tsrc["obj"])
    mat = src_mat.copy()
    mat.name = style + "_coleta"
    w, h = img.size
    px = lift_ends(pixels(img), w, h).reshape(-1, 4)
    px[:, :3] = np.clip(px[:, :3] * median_grey(pixels(tex_of(hair)[1])) / median_grey(px), 0, 1)
    tex = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
    tex.image = png(mat.name + "_gris", w, h, px.ravel(), os.path.join(TEX, style, mat.name + ".png"))
    return mat


def side_tails(hair, joints, tgt, src):
    """The twin tails of src['tails'] (chains longer than COLETA_TAIL_MIN) added to the fitted hair (build frame): their
    cards (islands weighted on the chain) fitted like their source, shrunk about the root (COLITA_LEN along the tail,
    COLITA_W across), the root moved onto the hair (COLITA_DEG, COLITA_BACK, COLITA_SINK) and the tail turned outward by
    the first COLITA_TILT step clear of the hair, the body and the spring colliders; material src['tail_mat'], joints
    renamed HairJoint-colita_<L|R>_<i>. Returns the joints, info and the spring group."""
    tsrc = src["tails"]
    tails, kt, M = placed(tsrc["obj"], "colas_" + hair.name, tsrc, tgt)
    tj = {n: (M @ p, par) for n, (p, par) in tsrc["joints"].items()}
    me = tails.data
    lab = island_labels(me)
    gname = {g.index: g.name for g in tails.vertex_groups}
    co = np.array([v.co for v in me.vertices])
    hair_bvh = BVHTree.FromPolygons([v.co for v in hair.data.vertices], [tuple(p.vertices) for p in hair.data.polygons])
    body = body_bvh(tgt["body"])
    km = float(np.mean(kt))
    spheres = spring_spheres(tgt, km)
    lo, hi = tgt["lo"], tgt["hi"]
    centre = Vector((0, tgt["head"].y + COLITA_BACK, (lo[2] + hi[2]) / 2))
    out, info, rename, keep, roots, hits = dict(joints), {}, {}, set(), [], []
    for c in chains_of(tj).values():
        ps = np.array([tj[n][0] for n in c])
        if np.linalg.norm(np.diff(ps, axis=0), axis=1).sum() < COLETA_TAIL_MIN:
            continue
        sx = 1 if ps[0][0] > 0 else -1
        side = "L" if sx > 0 else "R"
        isl = {lab[v.index] for v in me.vertices for g in v.groups if gname[g.group] in c and g.weight > 0}
        vi = np.array([i for i in range(len(co)) if lab[i] in isl])
        assert all(gname[g.group] in c or gname[g.group] == HEAD for i in vi for g in me.vertices[i].groups), side
        keep |= isl
        a = (ps[-1] - ps[0]) / np.linalg.norm(ps[-1] - ps[0])

        def shrink(p):                                    # about the source root, along and across the tail axis
            d = p - ps[0]
            return COLITA_W * d + (COLITA_LEN - COLITA_W) * (d @ a)[:, None] * a
        th = math.radians(COLITA_DEG)
        loc, nrm = hair_hit(hair_bvh, centre, centre + Vector((sx * math.sin(th), 0, math.cos(th))))
        r1 = np.array(loc - nrm * COLITA_SINK)
        dv, dj = shrink(co[vi]), shrink(ps)
        far = np.linalg.norm(dv, axis=1) > COLITA_ROOT_ZONE
        vpos = {int(i): k for k, i in enumerate(vi)}
        tris = [[vpos[v] for v in p.vertices] for p in me.polygons
                if lab[p.vertices[0]] in isl and all(far[vpos[v]] for v in p.vertices)]
        best = None
        for deg in COLITA_TILT:
            R = np.array(Matrix.Rotation(-sx * math.radians(deg), 3, "Y"))
            pv_, pj = r1 + dv @ R.T, r1 + dj @ R.T
            in_body = sum(1 for p in pv_[far] for loc_, n_, _, d in [body.find_nearest(Vector(p))]
                          if (Vector(p) - loc_).dot(n_) < 0 or d < BRAID_GAP)
            crossing = len(hair_bvh.overlap(BVHTree.FromPolygons([Vector(p) for p in pv_], tris)))
            in_spheres = sum(1 for p in pj[1:] for cc, r in spheres if (Vector(p) - cc).length < r)
            score = (in_body + crossing + in_spheres, deg)
            if best is None or score < best[0]:
                best = (score, deg, pv_, pj, dict(tilt_deg=deg, body_verts=in_body, crossing_hair_faces=crossing,
                                                   joints_in_colliders=in_spheres))
            if score[0] == 0:
                break
        _, _, pv_, pj, st = best
        co[vi] = pv_
        names = ["%scolita_%s_%d" % (HAIR_JOINT, side, i) for i in range(len(c))]
        for i, n in enumerate(names):
            out[n] = (Vector(pj[i]), names[i - 1] if i else None)
            rename[c[i]] = n
        roots.append(names[0])
        g = next(g for g in tsrc["springs"] if c[0] in g["roots"])
        hits.append((g, g["hitRadius"]))
        st["len_cm"] = round(float(np.linalg.norm(np.diff(pj, axis=0), axis=1).sum()) * 100, 1)
        st["tip_z"] = round(float(pv_[:, 2].min()), 3)
        info["colita_" + side] = st
    assert len(roots) == 2, ("twin tails", len(roots))
    me.vertices.foreach_set("co", co.ravel())
    drop_faces(tails, {p.index for p in me.polygons if lab[p.vertices[0]] not in keep})
    for vg in list(tails.vertex_groups):
        if vg.name in rename:
            vg.name = rename[vg.name]
        elif vg.name != HEAD:
            tails.vertex_groups.remove(vg)
    assert len(me.materials) == 1, [m.name for m in me.materials]
    me.materials[0] = src["tail_mat"]
    info["tail_tris"] = sum(len(p.vertices) - 2 for p in me.polygons)
    for o in bpy.context.scene.objects:
        o.select_set(o in (hair, tails))
    bpy.context.view_layer.objects.active = hair
    bpy.ops.object.join()
    info["joints_added"] = len(rename)
    g, r = max(hits, key=lambda x: x[1])
    group = dict(stiffness=g["stiffiness"], gravityPower=g["gravityPower"], gravityDir=g["gravityDir"],
                 drag=g["dragForce"], hitRadius=round(r * km * COLITA_W, 5), roots=roots)
    return out, info, group


# ------------------------------------------------------------------ crown braid variants

def crown(hair, tgt):
    """One 3-strand braid (strands(), width CROWN_W) added to the fitted hair (build frame) on its hair material, 100%
    Head: an arc in a plane through the head-skin box mid height CROWN_Y behind the Head bone, leaning forward by
    CROWN_TILT_DEG, from CROWN_END_DEG on one side over the top to the other; its centre sits half a braid depth plus
    CROWN_GAP over the outer hair surface (rays toward the arc centre, under the whole width, running median then mean
    over BAND_ENVELOPE_DEG), and over the last CROWN_TUCK_DEG at each end dives to CROWN_SINK under it. Returns info."""
    me = hair.data
    mi = next(i for i, m in enumerate(me.materials) if m.name.endswith("_pelo_01"))
    old = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])
    body = body_bvh(tgt["body"])
    lo, hi = tgt["lo"], tgt["hi"]
    O = Vector((0, tgt["head"].y + CROWN_Y, (lo[2] + hi[2]) / 2))
    a = math.radians(CROWN_TILT_DEG)
    U = Vector((0, -math.sin(a), math.cos(a)))          # arc top direction
    N = Vector((1, 0, 0)).cross(U)                       # arc plane normal (the braid width runs along it)
    reach = 0.5

    def d_of(t):
        return Vector((math.sin(t), 0, 0)) + U * math.cos(t)

    def hair_r(t, o):
        d = d_of(t)
        hit = old.ray_cast(O + N * o + d * reach, -d, reach)
        return reach - hit[3] if hit[0] is not None else None
    end, step = math.radians(CROWN_END_DEG), math.radians(0.5)
    env = int(round(BAND_ENVELOPE_DEG / 0.5))
    fine = np.arange(-end - 2 * env * step, end + 2 * env * step + step / 2, step)
    raw = np.array([max([r for r in (hair_r(t, o) for o in (-CROWN_W / 2, 0, CROWN_W / 2)) if r is not None] or [0.0])
                    for t in fine])
    pad = np.pad(raw, env, mode="edge")
    med = np.array([np.median(pad[i:i + 2 * env + 1]) for i in range(len(raw))])
    pad = np.pad(med, env, mode="edge")
    need = np.array([pad[i:i + 2 * env + 1].mean() for i in range(len(raw))])
    th = np.linspace(-end, end, CROWN_SEGS)
    half = (BRAID_DEPTH + STRAND_D) * CROWN_W
    tuck = smoothstep((np.abs(th) - (end - math.radians(CROWN_TUCK_DEG))) / math.radians(CROWN_TUCK_DEG))
    rad = np.interp(th, fine, need) + (half + CROWN_GAP) * (1 - tuck) - CROWN_SINK * tuck
    c = resample(np.array([O + d_of(t) * r for t, r in zip(th, rad)]), CROWN_SEGS)
    s = np.concatenate(([0], np.cumsum(np.linalg.norm(np.diff(c, axis=0), axis=1))))
    T = np.gradient(c, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    D = c - np.array(O)                                  # through the braid: outward from the arc centre
    D -= T * (D * T).sum(1)[:, None]
    D /= np.linalg.norm(D, axis=1)[:, None]
    W = np.cross(D, T)
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    n0 = len(bm.verts)
    rows = []
    strands(bm, rows, uvl, mi, c, s, W, D, CROWN_W, CROWN_W, s[-1], 0.0, lambda x: [(HEAD, 1.0)])
    # rest checks: off the body by BRAID_GAP (stragglers of the tucked ends pushed out); faces crossing the base hair
    # (the tucked ends do by design) and the inner side's clearance over the raw hair on the visible arc
    stray = 0
    bm.verts.index_update()
    for vt in list(bm.verts)[n0:]:
        loc, nrm, _, d = body.find_nearest(vt.co)
        if (vt.co - loc).dot(nrm) < 0 or d < BRAID_GAP * 0.5:
            vt.co = loc + nrm * BRAID_GAP
            stray += 1
    tris = [tuple(v.index for v in f.verts) for f in bm.faces if f.verts[0].index >= n0]
    crossing = len(old.overlap(BVHTree.FromPolygons([v.co for v in bm.verts], tris)))
    vis = np.abs(th) < end - math.radians(CROWN_TUCK_DEG)
    gaps = [(r - half - hair_r(t, 0)) * 1000 for t, r, v in zip(th, rad, vis) if v and hair_r(t, 0) is not None]
    bm.to_mesh(me)
    bm.free()
    vg = hair.vertex_groups.get(HEAD) or hair.vertex_groups.new(name=HEAD)
    vg.add(range(n0, len(me.vertices)), 1.0, "REPLACE")
    top = c[len(c) // 2]
    return dict(crown_cm=round(float(s[-1]) * 100, 1), crown_tris=sum(len(f) - 2 for f in tris),
                crossing_hair_faces=crossing, pushed_verts=stray, top_y_mm=round(float(top[1]) * 1000, 1),
                ends_yz=tuple(round(float(x), 3) for x in (c[0][1], c[0][2])),
                clear_mm=(round(min(gaps), 1), round(float(np.median(gaps)), 1), round(max(gaps), 1)))


def placed(obj, name, src, tgt):
    """Copy of a source part (hair or accessory) fitted onto tgt; returns it, the per-axis scale and the map."""
    k = (tgt["hi"] - tgt["lo"]) / (src["hi"] - src["lo"])
    out = obj.copy()
    out.data = obj.data.copy()
    bpy.context.scene.collection.objects.link(out)
    out.name = out.data.name = name
    S = Matrix.Diagonal((k[0], k[1], k[2], 1.0))
    # box onto box: anchoring on the Head bone left the cap 7 mm under the skull top on the other sex
    M = Matrix.Translation(Vector(tgt["lo"])) @ S @ Matrix.Translation(-Vector(src["lo"]))
    out.data.transform(M)
    return out, k, M


def skin_export(obj, tgt, joints, path):
    """Skin obj to a copy of the body rig plus the hair joints and export it; obj and the copy are removed."""
    rig = tgt["rig"].copy()           # a copy: the body rig stays clean for the next style and sex
    rig.data = tgt["rig"].data.copy()
    bpy.context.scene.collection.objects.link(rig)
    add_joints(rig, joints)
    obj.parent = rig
    obj.matrix_parent_inverse = rig.matrix_world.inverted()
    mod = obj.modifiers.new("Armature", "ARMATURE")
    mod.object = rig
    stray = [g.name for g in obj.vertex_groups if g.name not in rig.data.bones]
    assert not stray, (obj.name, "groups without a bone", stray[:3])
    pv.export(obj, rig, path)
    data = rig.data
    bpy.data.objects.remove(obj)
    bpy.data.objects.remove(rig)
    bpy.data.armatures.remove(data)


def adorno_styles(aid):
    """The style an accessory was cut from and its long copies."""
    style = (ADORNOS.get(aid) or VINCHAS[aid])[2]
    return [style] + [v for v, spec in LONG.items() if spec[0] == style]


def fit_adorno(aid, src, tgt, sex):
    """Accessory aid of the source style src onto tgt: the same map as its hair, with the hair joints it uses."""
    obj, _, M = placed(src["adornos"][aid], "adorno_%s_%s" % (aid, sex), src, tgt)
    # every hair joint, not only the weighted ones: a bone's orientation comes from its child, so a partial chain
    # gives other bindposes than the hair and the game could not bind the accessory to the hair bones
    joints = {n: (M @ p, par) for n, (p, par) in src["joints"].items()}
    path = os.path.join(ADORNOS_OUT, "adorno_%s_%s.fbx" % (aid, sex))
    skin_export(obj, tgt, joints, path)
    return path, list(joints)


def vincha_source(vid, src):
    """Copy of the accessory a headband carries, materials and textures renamed after vid (adornos/<vid>/), plus
    the band material <vid>_banda: a solid PNG of the carried accessory's other (outer) colour, lighter on top."""
    _, _, _, cut = VINCHAS[vid]
    acc = src["adornos"][cut]
    obj = acc.copy()
    obj.data = acc.data.copy()
    bpy.context.scene.collection.objects.link(obj)
    obj.name = obj.data.name = "src_adorno_" + vid
    tex_dir = os.path.join(ADORNOS_OUT, vid)
    os.makedirs(tex_dir, exist_ok=True)
    me = obj.data
    uv = np.empty(len(me.loops) * 2, np.float32)
    me.uv_layers.active.data.foreach_get("uv", uv)
    uv = uv.reshape(-1, 2)
    outer = None
    for i, mat in enumerate(me.materials):
        name = vid + mat.name[len(cut):]
        mat = mat.copy()
        mat.name = name
        me.materials[i] = mat
        tex = next(n for n in mat.node_tree.nodes if n.type == "TEX_IMAGE")
        w, h = tex.image.size
        px = pixels(tex.image)
        tex.image = png(name, w, h, px, os.path.join(tex_dir, name + ".png"))
        if name != vid:                                   # the outer side (hair material of the source)
            loops = [li for p in me.polygons if p.material_index == i for li in p.loop_indices]
            t = np.clip((uv[loops] % 1.0) * (w, h), 0, (w - 1, h - 1)).astype(int)
            c = px.reshape(h, w, 4)[t[:, 1], t[:, 0]]
            outer = np.median(c[c[:, 3] > 0.5, :3], 0)
    assert outer is not None, (vid, "no outer material")
    tw, th = BAND_TEX
    v = (np.arange(th) + 0.5) / th
    glow = BAND_SHINE * np.exp(-((v - 0.25) / 0.07) ** 2)    # v 0.25 = top of the section (add_band)
    col = outer[None, :] + (1 - outer[None, :]) * glow[:, None]
    px = np.ones((th, tw, 4), np.float32)
    px[:, :, :3] = col[:, None, :]
    name = vid + "_banda"
    band = bpy.data.materials.new(name)
    band.use_nodes = True
    nt = band.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    t = nt.nodes.new("ShaderNodeTexImage")
    t.image = png(name, tw, th, px.ravel(), os.path.join(tex_dir, name + ".png"))
    nt.links.new(t.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.3
    me.materials.append(band)
    return obj, [round(float(x), 3) for x in outer]


def surface_r(bvh, zc, th, y, reach=0.5):
    """Distance from (0, y, zc) to the outer surface of a mesh (bvh) along angle th in the XZ plane (0 = up)."""
    d = Vector((math.sin(th), 0, math.cos(th)))
    hit = bvh.ray_cast(Vector((0, y, zc)) + reach * d, -d, reach)
    return reach - hit[3] if hit[0] is not None else None


def seat_ears(obj, ref, hair, tgt):
    """Moves each carried ear (one per side) along its direction from the head centre by how much higher or lower
    the outer surface of `hair` is than that of `ref` (the hair the ears came on) under it: on short hair they sit
    on the hair instead of floating. Both ears take the smaller shift: a side ponytail (melena) pushed one ear 5 cm
    out. Returns the shift per side in mm."""
    zc = (tgt["lo"][2] + tgt["hi"][2]) / 2
    bvhs = [BVHTree.FromPolygons([v.co for v in o.data.vertices], [tuple(p.vertices) for p in o.data.polygons])
            for o in (ref, hair)]
    me = obj.data
    co = np.array([v.co for v in me.vertices])
    sides = []
    for sgn in (1, -1):
        idx = np.where(co[:, 0] * sgn > 0)[0]
        c = co[idx].mean(0)
        th = math.atan2(c[0], c[2] - zc)
        ys = np.linspace(co[idx, 1].min(), co[idx, 1].max(), 5)
        r = []
        for b in bvhs:
            hits = [x for x in (surface_r(b, zc, th, y) for y in ys) if x is not None]
            r.append(max(hits) if hits else None)
        sides.append((idx, th, r[1] - r[0] if None not in r else 0.0))
    delta = min(d for _, _, d in sides)
    for idx, th, _ in sides:
        co[idx] += np.array((math.sin(th), 0.0, math.cos(th))) * delta
    moved = dict(L=round(sides[0][2] * 1000, 1), R=round(sides[1][2] * 1000, 1), used=round(delta * 1000, 1))
    me.vertices.foreach_set("co", co.ravel())
    me.update()
    return moved


def add_band(obj, hair, tgt):
    """Headband on obj (a fitted vincha source, last material = band): an arc over the head in a plane just in
    front of the carried ears, BAND_CLEAR above the outer surface of the fitted `hair` (rays from outside
    toward the head centre, running median then mean: a smooth arc, spikes may poke through); where it meets an ear's front silhouette it
    slides behind the ear's front face and runs on BAND_TUCK_DEG there (hidden). Returns the measured clearance (mm) of the band's inner side over the hair."""
    me = obj.data
    co = np.array([v.co for v in me.vertices])
    lo, hi = tgt["lo"], tgt["hi"]
    yb = co[:, 1].min() - BAND_FRONT_GAP - BAND_WIDTH / 2
    zc = (lo[2] + hi[2]) / 2
    reach = 0.5
    bvh = BVHTree.FromPolygons([v.co for v in hair.data.vertices], [tuple(p.vertices) for p in hair.data.polygons])

    def hair_r(th, y):
        return surface_r(bvh, zc, th, y, reach)

    # ear silhouette seen from the front (ray along +Y): where the band enters it, it slides behind the ear
    ear_bvh = BVHTree.FromPolygons([v.co for v in me.vertices], [tuple(p.vertices) for p in me.polygons])

    def ear_front(x, z):
        hit = ear_bvh.ray_cast(Vector((x, yb - reach, z)), Vector((0, 1, 0)), 2 * reach)
        return hit[0].y if hit[0] is not None else None

    r0 = lambda t: (hair_r(t, yb) or 0.0) + BAND_CLEAR + BAND_THICK / 2   # rough band radius
    th_in, th_end = {}, {}
    deg = math.radians(1)
    for side, sgn in ((True, 1), (False, -1)):
        t = 0.0
        while ear_front(r0(t) * math.sin(t), zc + r0(t) * math.cos(t)) is None:
            t += sgn * deg / 4
            assert abs(t) < math.radians(90), (obj.name, "band never meets the ear")
        th_in[side], th_end[side] = t, t + sgn * math.radians(BAND_TUCK_DEG)
        e = th_end[side]
        assert ear_front(r0(e) * math.sin(e), zc + r0(e) * math.cos(e)) is not None, (obj.name, "band end off the ear")
    th = np.linspace(th_end[False], th_end[True], BAND_SEGS + 1)
    ramp = math.radians(BAND_TUCK_DEG) / 2
    ys = []
    for t in th:
        side = t > 0
        u = np.clip((abs(t) - abs(th_in[side]) + ramp / 3) / ramp, 0, 1)   # 0 in front, 1 behind the ear face
        f = ear_front(r0(t) * math.sin(t), zc + r0(t) * math.cos(t)) if u > 0 else None
        back = (f if f is not None else yb) + BAND_WIDTH / 2 + BAND_TUCK
        ys.append(yb + (max(back, yb) - yb) * u * u * (3 - 2 * u))
    # hair profile under the whole band width, on a fine angle grid, then envelope
    step = math.radians(0.5)
    fine = np.arange(th[0] - 2 * math.radians(BAND_ENVELOPE_DEG), th[-1] + 2 * math.radians(BAND_ENVELOPE_DEG), step)
    yf = np.interp(fine, th, ys)
    raw = np.array([max([r for r in (hair_r(t, y + o) for o in (-BAND_WIDTH / 2, 0, BAND_WIDTH / 2)) if r is not None]
                        or [0.0]) for t, y in zip(fine, yf)])
    n = int(round(math.radians(BAND_ENVELOPE_DEG) / step))
    pad = np.pad(raw, n, mode="edge")
    med = np.array([np.median(pad[i:i + 2 * n + 1]) for i in range(len(raw))])
    pad = np.pad(med, n, mode="edge")
    need = np.array([pad[i:i + 2 * n + 1].mean() for i in range(len(raw))])
    rad = np.interp(th, fine, need) + BAND_CLEAR + BAND_THICK / 2
    path = [Vector((r * math.sin(t), y, zc + r * math.cos(t))) for t, r, y in zip(th, rad, ys)]
    # rings: ellipse in the plane across the path; phi 90 deg (v 0.25) faces out
    bm = bmesh.new()
    bm.from_mesh(me)
    uvl = bm.loops.layers.uv.active
    n0 = len(bm.verts)
    rings = []
    for i, p in enumerate(path):
        tan = (path[min(i + 1, BAND_SEGS)] - path[max(i - 1, 0)]).normalized()
        w = Vector((0, 1, 0))
        w = (w - tan * w.dot(tan)).normalized()
        nrm = tan.cross(w).normalized()
        if nrm.dot(p - Vector((0, p.y, zc))) < 0:
            nrm = -nrm
        rings.append([bm.verts.new(p + (BAND_WIDTH / 2) * math.cos(f) * w + (BAND_THICK / 2) * math.sin(f) * nrm)
                      for f in (2 * math.pi * j / BAND_SIDES for j in range(BAND_SIDES))])
    mi = len(me.materials) - 1
    new = []
    for i in range(BAND_SEGS):
        for j in range(BAND_SIDES):
            k = (j + 1) % BAND_SIDES
            f = bm.faces.new((rings[i][j], rings[i + 1][j], rings[i + 1][k], rings[i][k]))
            for lp, (a, b) in zip(f.loops, ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1))):
                lp[uvl].uv = (a / BAND_SEGS, b / BAND_SIDES)
            new.append(f)
    for ring in (rings[0], rings[-1][::-1]):
        f = bm.faces.new(ring)
        for lp in f.loops:
            lp[uvl].uv = (0.5, 0.75)                     # cap: plain colour (stripe is at v 0.25)
        new.append(f)
    for f in new:
        f.material_index = mi
        f.smooth = True
    bmesh.ops.recalc_face_normals(bm, faces=new)
    bm.to_mesh(me)
    bm.free()
    obj.vertex_groups[HEAD].add(range(n0, len(me.vertices)), 1.0, "REPLACE")
    # clearance of the inner side (outside the tuck zones) over the hair, along the same rays
    gaps = []
    for i, t in enumerate(th):
        if not th_in[False] < t < th_in[True]:
            continue
        r = hair_r(t, ys[i])
        if r is not None:
            gaps.append((rad[i] - BAND_THICK / 2 - r) * 1000)
    return dict(clear_mm=(round(min(gaps), 1), round(float(np.median(gaps)), 1), round(max(gaps), 1)),
                ears_deg=(round(math.degrees(th_in[False])), round(math.degrees(th_in[True]))),
                band_y_mm=round(yb * 1000, 1))


def fit_vincha(vid, vsrc, src, tgt, sex, style=None, hsrc=None):
    """Headband vid: its carried accessory fitted like its hair, band measured on that fitted hair. With a style
    (its hair source hsrc): a copy for that style, adorno_<vid>_<style>_<sex>, ears seated on that hair
    (seat_ears) and band measured on it; the game picks it when that style is worn."""
    tag = vid if style is None else "%s_%s" % (vid, style)
    obj, _, _ = placed(vsrc, "adorno_%s_%s" % (tag, sex), src, tgt)
    hair, _, _ = placed(src["obj"], "medida_%s_%s" % (tag, sex), src, tgt)
    info = {}
    if hsrc is not None:
        own, _, _ = placed(hsrc["obj"], "medida_%s_%s_propio" % (tag, sex), hsrc, tgt)
        info["ears_mm"] = seat_ears(obj, hair, own, tgt)
        bpy.data.objects.remove(hair)
        hair = own
    info.update(add_band(obj, hair, tgt))
    bpy.data.objects.remove(hair)
    path = os.path.join(ADORNOS_OUT, "adorno_%s_%s.fbx" % (tag, sex))
    skin_export(obj, tgt, {}, path)
    print("@@ vincha %s %s %s" % (tag, sex, info))
    return path


# ------------------------------------------------------------------ ribbon bows

def bvh_of(*objs):
    co, polys = [], []
    for o in objs:
        polys += [tuple(len(co) + i for i in p.vertices) for p in o.data.polygons]
        co += [o.matrix_world @ v.co for v in o.data.vertices]
    return BVHTree.FromPolygons(co, polys)


def sweep(bm, uvl, c, a_dir, rw, rd, front, closed=False, bend=None, along=None):
    """Ribbon swept along centre line c: section an ellipse rw x rd, its width along a_dir (made square to the path)
    and its thickness along their normal b, turned toward `front` at ring 0 (closed paths: a quarter along);
    bend(i, ca) shifts the section vertices along b, along(i, ca) along the path (ca: place across the width, -1..1).
    Open ends get a fan cap. UV v across the width (rows of the satin texture)."""
    n = len(c)
    T = np.roll(c, -1, 0) - np.roll(c, 1, 0) if closed else np.gradient(c, axis=0)
    T /= np.linalg.norm(T, axis=1)[:, None]
    A = a_dir - T * (a_dir * T).sum(1)[:, None]
    A /= np.linalg.norm(A, axis=1)[:, None]
    B = np.cross(T, A)
    if B[n // 4 if closed else 0].dot(front) < 0:
        B = -B
    th = 2 * np.pi * np.arange(BOW_SIDES) / BOW_SIDES
    ca, sa = np.cos(th), np.sin(th)
    rings = []
    for i in range(n):
        off = bend(i, ca) if bend else 0 * ca
        al = along(i, ca) if along else 0 * ca
        rings.append([bm.verts.new(c[i] + A[i] * rw[i] * ca[j] + B[i] * (rd[i] * sa[j] + off[j]) + T[i] * al[j])
                      for j in range(BOW_SIDES)])
    for i in range(n if closed else n - 1):
        r0, r1 = rings[i], rings[(i + 1) % n]
        for j in range(BOW_SIDES):
            jj = (j + 1) % BOW_SIDES
            f = bm.faces.new((r0[j], r0[jj], r1[jj], r1[j]))
            for lp, x in zip(f.loops, (j, jj, jj, j)):
                lp[uvl].uv = (0.5, (1 + ca[x]) / 2)
    if not closed:
        for ring in (rings[0], rings[-1]):
            mid = bm.verts.new(sum((v.co for v in ring), Vector()) / BOW_SIDES)
            for j in range(BOW_SIDES):
                f = bm.faces.new((mid, ring[j], ring[(j + 1) % BOW_SIDES]))
                for lp in f.loops:
                    lp[uvl].uv = (0.5, 0.5)


def bow_material(bid):
    """Material bid (one per build: a second came out as bid.001) with its satin PNG in adornos/<bid>/: the solid
    colour, edges a little darker, a lighter band along the ribbon."""
    mat = bpy.data.materials.get(bid)
    if mat is not None:
        return mat
    tw, th = BOW_TEX
    v = (np.arange(th) + 0.5) / th
    rows = np.array(LAZOS[bid][2])[None, :] * (1 - BOW_EDGE * np.abs(2 * v - 1) ** 4)[:, None]
    rows += (1 - rows) * (BOW_SHINE * np.exp(-((v - BOW_SHINE_V[0]) / BOW_SHINE_V[1]) ** 2))[:, None]
    px = np.ones((th, tw, 4), np.float32)
    px[:, :, :3] = rows[:, None, :]
    tex_dir = os.path.join(ADORNOS_OUT, bid)
    os.makedirs(tex_dir, exist_ok=True)
    mat = bpy.data.materials.new(bid)
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    tx = nt.nodes.new("ShaderNodeTexImage")
    tx.image = png(bid, tw, th, px.ravel(), os.path.join(tex_dir, bid + ".png"))
    nt.links.new(tx.outputs["Color"], bsdf.inputs["Base Color"])
    bsdf.inputs["Roughness"].default_value = 0.35
    return mat


def bow_mesh(bid):
    """Ribbon bow bid (LAZOS) in its own frame (see BOW_LOOP): two hollow loops (closed ribbons, puffy, creased
    toward the knot), a rounded wrapped knot and two tails with a V cut; every part a closed tube, material bid."""
    s = LAZOS[bid][3]
    bm = bmesh.new()
    uvl = bm.loops.layers.uv.new("UVMap")
    ht = max(BOW_T * s, BOW_T_MIN) / 2
    L, P, D = BOW_LOOP * s, BOW_PINCH * s, BOW_LOOP_D * s
    h0, h1 = (h * s / 2 for h in BOW_LOOP_H)
    t = np.linspace(0, 2 * np.pi, BOW_SEGS, endpoint=False)
    u = (1 - np.cos(t)) / 2                                 # 0 at the knot, 1 at the loop's outer end
    shape = np.sin(np.pi / 2 * np.clip(u / BOW_FULL, 0, 1)) * (1 - BOW_TIP_ROUND * smoothstep((u - BOW_FULL) / (1 - BOW_FULL)))
    up = np.tile((0.0, 0.0, 1.0), (max(BOW_SEGS, BOW_RINGS), 1))
    front = np.array((0.0, -1.0, 0.0))

    def loop_bend(i, ca):
        return s * (BOW_BULGE * math.sqrt(u[i]) * (1 - ca ** 2) + BOW_FOLD * (1 - u[i]) ** 2 * np.sin(BOW_FOLDS * np.pi * ca))
    for sg in (1, -1):
        x = sg * (-P + (L + P) * u)
        c = np.stack((x, -D * np.sqrt(u) * (1 + np.sin(t)), np.abs(x) * math.tan(math.radians(BOW_RISE_DEG))), 1)
        sweep(bm, uvl, c, up[:BOW_SEGS], h0 + (h1 - h0) * shape, np.full(BOW_SEGS, ht), front, True, loop_bend)
    kx, kz, ky = (k * s for k in BOW_KNOT)
    xs = np.linspace(-kx, kx, BOW_RINGS)
    f = np.maximum((1 - np.abs(xs / kx) ** 4) ** 0.25, 0.35)    # flat middle, rounded ends
    c = np.stack((xs, np.full(BOW_RINGS, -BOW_KNOT_FWD * ky), np.zeros(BOW_RINGS)), 1)
    sweep(bm, uvl, c, up[:BOW_RINGS], kz * f, ky * f, front)
    sl = np.linspace(0, 1, BOW_RINGS)[:, None]
    a = math.radians(BOW_TAIL_DEG)
    for sg in (1, -1):
        d = np.array((sg * math.sin(a), 0, -math.cos(a)))
        out = np.array((sg * math.cos(a), 0, math.sin(a)))
        c = BOW_TAIL * s * (d * sl + out * BOW_TAIL_CURL * sl ** 2) + np.array((0, -BOW_KNOT_FWD * ky / 2, 0))
        tw = np.interp(sl[:, 0], (0, 1), BOW_TAIL_W) * s
        sweep(bm, uvl, c, np.tile(out, (BOW_RINGS, 1)), tw, np.full(BOW_RINGS, ht), front,
              along=lambda i, ca: -BOW_V * s * sl[i, 0] * (1 - np.abs(ca)))
    for fc in bm.faces:
        fc.smooth = True
    bmesh.ops.recalc_face_normals(bm, faces=bm.faces[:])
    me = bpy.data.meshes.new("lazo_" + bid)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(bow_material(bid))
    return me


def bow_frame(seat, n, up, roll=0.0):
    """Bow frame: knot at seat, facing n, its up toward `up` (made square to n) turned about n by roll (radians)."""
    Y = -n.normalized()
    Z = Matrix.Rotation(roll, 3, -Y) @ (up - Y * up.dot(Y)).normalized()
    M = Matrix((Y.cross(Z), Y, Z)).transposed().to_4x4()
    M.translation = seat
    return M


def seat_bow(me, bvh, centre, push, reach):
    """Moves the placed bow mesh along push until BOW_SEAT_PCT % of its vertices are within BOW_GAP of the outer
    surface of bvh, measured on rays from centre (cast from `reach` out): on the hair, neither floating nor buried.
    Returns the shift and the clearance (min, that percentile, median) in mm."""
    co = np.array([v.co for v in me.vertices])

    def clearance():
        out = []
        for p in co:
            d = Vector(p) - centre
            r = d.length
            d.normalize()
            hit = bvh.ray_cast(centre + d * reach, -d, reach)
            if hit[0] is not None:
                out.append(r - (reach - hit[3]))
        return np.array(out)
    moved = 0.0
    for _ in range(BOW_SEAT_ITERS):
        step = BOW_GAP - np.percentile(clearance(), BOW_SEAT_PCT)
        co += np.array(push) * step
        moved += step
    me.vertices.foreach_set("co", co.ravel())
    me.update()
    c = clearance() * 1000
    return dict(moved_mm=round(float(moved) * 1000, 1),
                clear_mm=tuple(round(float(x), 1) for x in (c.min(), np.percentile(c, BOW_SEAT_PCT), np.median(c))))


def bows(tmpl, name, seats, bvh, tgt):
    """One object of bows (copies of mesh tmpl), each seat (frame, ray centre, push, reach, bone) seated on bvh and
    weighted 100% on its bone. Returns it and per-bow stats (plus the closest approach to the body, mm)."""
    body = body_bvh(tgt["body"])
    bm = bmesh.new()
    groups, info = [], []
    for M, centre, push, reach, bone, bend in seats:
        me = tmpl.copy()
        if bend is not None:
            seat_knot(me, M, bend, bvh, centre, push)
            st = bend
        else:
            me.transform(M)
            st = seat_bow(me, bvh, centre, push, reach)
        st["body_mm"] = round(min((v.co - loc).dot(nrm) for v in me.vertices
                                  for loc, nrm, _, _ in [body.find_nearest(v.co)]) * 1000, 1)
        info.append(st)
        n0 = len(bm.verts)
        bm.from_mesh(me)
        groups.append((bone, range(n0, len(bm.verts))))
        bpy.data.meshes.remove(me)
    me = bpy.data.meshes.new(name)
    bm.to_mesh(me)
    bm.free()
    me.materials.append(tmpl.materials[0])
    obj = bpy.data.objects.new(name, me)
    bpy.context.scene.collection.objects.link(obj)
    for bone, idx in groups:
        (obj.vertex_groups.get(bone) or obj.vertex_groups.new(name=bone)).add(list(idx), 1.0, "REPLACE")
    return obj, info


def hair_hit(bvh, centre, p, reach=0.5):
    """Outer hair surface on the ray from centre through p: (point, normal turned outward) or None."""
    d = (p - centre).normalized()
    loc, nrm, _, _ = bvh.ray_cast(centre + d * reach, -d, reach)
    return None if loc is None else (loc, nrm if nrm.dot(d) > 0 else -nrm)


def side_seats(bvh, tgt, style):
    """lazos_grandes: one seat per side of the head on the fitted hair (SIDE_* constants), 100% Head; the frame lies
    tangent to the hair (turned SIDE_FWD forward); seat_knot drapes and seats it."""
    zc = (tgt["lo"][2] + tgt["hi"][2]) / 2
    y0 = tgt["head"].y + SIDE_BACK_STYLE.get(style, SIDE_BACK)
    centre = Vector((0, y0, zc))
    out = []
    for sx in (1, -1):
        nrm = Vector()
        for dt, dy in ((0, 0), (1, 0), (-1, 0), (0, 1), (0, -1)):
            th = sx * math.radians(SIDE_DEG + dt * HAIR_NORMAL_DEG)
            hit = hair_hit(bvh, centre, centre + Vector((math.sin(th), dy * HAIR_NORMAL_Y, math.cos(th))))
            nrm += hit[1]
            if dt == dy == 0:
                S = hit[0]
        n = (nrm.normalized() + Vector((0, -SIDE_FWD, 0))).normalized()
        # loops along the head outline seen from the front (a roll about n left them front-back: an edge from the front)
        th = sx * math.radians(SIDE_DEG)
        t = Vector((math.cos(th), 0, -math.sin(th)))
        X = (t - n * t.dot(n)).normalized()
        up = n.cross(X)                                   # = X x Y of the frame (Y = -n)
        M = bow_frame(S, n, up if up.z > 0 else -up)
        out.append((M, centre, None, 0.5, HEAD, {}))
    return out


def hair_depth(bvh, M, x, z, reach=0.3):
    """Depth (bow frame y, toward the head) of the outermost hair under the bow-plane point (x, z), or nan."""
    Y = M.col[1].xyz
    hit = bvh.ray_cast(M @ Vector((x, -reach, z)), Y, 2 * reach)[0]
    return (hit - M.translation).dot(Y) if hit is not None else np.nan


def seat_knot(me, M, st, bvh, centre, _push):
    """Bow mesh (own frame) draped on the hair (see FOOT_BIN), placed with M and moved along the ray from centre until
    its knot back is KNOT_GAP over the hair. Fills st with the knot gap and, per FOOT_BIN cell under the bow (lowest
    vertex vs the raw hair along the bow normal) the gap: min (dip), median, 90th percentile, max (mm)."""
    co = np.array([v.co for v in me.vertices])
    lo = co[:, [0, 2]].min(0) - FOOT_BIN
    n = np.ceil((co[:, [0, 2]].max(0) + FOOT_BIN - lo) / FOOT_BIN).astype(int) + 1
    raw = np.array([[hair_depth(bvh, M, lo[0] + i * FOOT_BIN, lo[1] + j * FOOT_BIN) for j in range(n[1])]
                    for i in range(n[0])])
    H = raw.copy()
    while np.isnan(H).any() and not np.isnan(H).all():     # past the head outline: carry the nearest hair on
        P = np.pad(H, 1, constant_values=np.nan)
        nb = np.stack([P[1 + a:P.shape[0] - 1 + a, 1 + b:P.shape[1] - 1 + b] for a, b in ((0, 1), (0, -1), (1, 0), (-1, 0))])
        H = np.where(np.isnan(H), np.nanmean(np.where(np.isnan(nb), np.nan, nb), 0), H)
    for f in (np.median, np.mean):
        P = np.pad(H, DRAPE_R, mode="edge")
        w = 2 * DRAPE_R + 1
        H = np.array([[f(P[i:i + w, j:j + w]) for j in range(n[1])] for i in range(n[0])])
    # follow only the hair's curvature: drop its best-fit plane, or the drape lays the bow flat on the hair and the
    # forward turn (SIDE_FWD) is lost (from the front it read as a thin edge)
    gx, gz = np.meshgrid(lo[0] + np.arange(n[0]) * FOOT_BIN, lo[1] + np.arange(n[1]) * FOOT_BIN, indexing="ij")
    A = np.stack((np.ones(gx.size), gx.ravel(), gz.ravel()), 1)
    c = np.linalg.lstsq(A, H.ravel(), rcond=None)[0]
    H = H - c[1] * gx - c[2] * gz
    g = (co[:, [0, 2]] - lo) / FOOT_BIN                     # bilinear lookup
    i0 = np.clip(np.floor(g).astype(int), 0, n - 2)
    t = g - i0
    h = (H[i0[:, 0], i0[:, 1]] * (1 - t[:, 0]) * (1 - t[:, 1]) + H[i0[:, 0] + 1, i0[:, 1]] * t[:, 0] * (1 - t[:, 1])
         + H[i0[:, 0], i0[:, 1] + 1] * (1 - t[:, 0]) * t[:, 1] + H[i0[:, 0] + 1, i0[:, 1] + 1] * t[:, 0] * t[:, 1])
    k0 = np.round(-lo / FOOT_BIN).astype(int)
    co[:, 1] += h - H[k0[0], k0[1]]
    me.vertices.foreach_set("co", co.ravel())
    me.transform(M)
    kb = M @ Vector((0, (1 - BOW_KNOT_FWD) * BOW_KNOT[2] * LAZOS["lazos_grandes"][3], 0))
    for _ in range(BOW_SEAT_ITERS):
        d = (kb - centre).normalized()
        step = d * (KNOT_GAP - (kb - hair_hit(bvh, centre, kb)[0]).dot(d))
        kb += step
        me.transform(Matrix.Translation(step))
        M = Matrix.Translation(step) @ M
    cell = np.round((co[:, [0, 2]] - lo) / FOOT_BIN).astype(int)
    low = {}
    for c, y in zip(map(tuple, cell), co[:, 1]):
        low[c] = max(low.get(c, -1.0), y)
    gaps = [hair_depth(bvh, M, lo[0] + i * FOOT_BIN, lo[1] + j * FOOT_BIN) - y for (i, j), y in low.items()]
    g = np.array([x for x in gaps if not np.isnan(x)]) * 1000
    d = (kb - centre).normalized()
    st.update(knot_mm=round((kb - hair_hit(bvh, centre, kb)[0]).dot(d) * 1000, 1),
              foot_mm=tuple(round(float(np.percentile(g, q)), 1) for q in (0, 50, 90, 100)))


def coleta_seats(joints, s, at=COLETA_AT, prefix=None):
    """lazitos on coletas: one seat per twin tail (chains longer than COLETA_TAIL_MIN, or rooted at a joint named
    prefix...) at `at` of its first bone, outside it, weighted on the tail's root joint; s: the bow size (start and
    ray reach)."""
    out = []
    for c in chains_of(joints).values():
        ps = [joints[n][0] for n in c]
        if prefix is not None:
            if not c[0].startswith(prefix):
                continue
        elif sum((b - a).length for a, b in zip(ps, ps[1:])) < COLETA_TAIL_MIN:
            continue
        td = (ps[1] - ps[0]).normalized()
        n = Vector((1 if ps[0].x > 0 else -1, -COLETA_FWD, COLETA_UP))
        n = (n - td * n.dot(td)).normalized()
        q = ps[0] + (ps[1] - ps[0]) * at
        out.append((bow_frame(q + n * BOW_LOOP * s, n, -td), q, n, 2 * BOW_LOOP * s, c[0], None))
    assert len(out) == 2, ("coletas tails", len(out))
    return out


def tie_seats(ties, s):
    """lazitos on trenzas: one seat per braid tie (braid() info), facing out of the body, on the last braid joint."""
    return [(bow_frame(ct + dt * BOW_LOOP * s, dt, -tt), ct, dt, 2 * BOW_LOOP * s,
             "%strenza_%s_%d" % (HAIR_JOINT, side, BRAID_JOINTS - 1), None) for side, (ct, tt, dt, wt) in ties.items()]


def all_styles():
    return list(STYLES) + list(LONG) + list(BRAIDED) + list(SIDE_TAILS) + list(CROWNS)


def fit(style, src, tgt, sex):
    hair, k, M = placed(src["obj"], "pelo_%s_%s" % (style, sex), src, tgt)
    joints = {n: (M @ p, par) for n, (p, par) in src["joints"].items()}
    grew, extra, tie = {}, [], None
    if style in LONG:
        joints, grew = grow(hair, joints, tgt, LONG[style])
    elif style in BRAIDED:
        joints, grew, tie, group = braid(hair, joints, tgt, BRAIDED[style], k)
        grew.pop("ties")
        extra = [group]
        tid = BRAIDED[style]["tie"]
    elif style in SIDE_TAILS:                          # the lazitos are built with the hair (its tails are)
        joints, grew, group = side_tails(hair, joints, tgt, src)
        extra = [group]
        tid = "lazitos_" + style
        tie, grew["lazitos"] = bows(bow_mesh("lazitos"), tid, coleta_seats(joints, LAZOS["lazitos"][3], COLITA_AT,
                                                                          HAIR_JOINT + "colita_"), bvh_of(hair), tgt)
    elif style in CROWNS:
        grew = crown(hair, tgt)
    co = np.array([v.co for v in hair.data.vertices])
    path = os.path.join(pv.OUT, "pelo_%s_%s.fbx" % (style, sex))
    if tie is not None:                                # every hair joint: same bindposes as the hair (fit_adorno)
        grew["tie"] = os.path.join(ADORNOS_OUT, "adorno_%s_%s.fbx" % (tid, sex))
        tie.name = tie.data.name = "adorno_%s_%s" % (tid, sex)
        skin_export(tie, tgt, joints, grew["tie"])
    skin_export(hair, tgt, joints, path)
    if src["joints"]:
        write_springs(style, sex, src["springs"], k, extra)   # same roots: Unity simulates the added joints under them
    return path, list(joints), dict(scale=tuple(round(float(x), 3) for x in k),
                                    lowest_below_neck=round(float(tgt["neck"] - co[:, 2].min()), 3),
                                    hair_bones=len(joints), spring_groups=len(src["springs"]) + len(extra), **grew)


# ------------------------------------------------------------------ check

def import_raw(path):
    """FBX in raw file axes (what Unity reads: Y up), like pv.verify."""
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=path, use_manual_orientation=True, axis_forward="Y", axis_up="Z")
    new = [o for o in bpy.data.objects if o not in before]
    meshes = [o for o in new if o.type == "MESH"]
    arms = [o for o in new if o.type == "ARMATURE"]
    assert len(meshes) == 1 and len(arms) == 1, [(o.name, o.type) for o in new]
    return meshes[0], arms[0], new


def skinned(o):
    ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
    co = np.array([ev.matrix_world @ v.co for v in ev.to_mesh().vertices])
    ev.to_mesh_clear()
    return co


def body_reference(sex):
    body, arm, new = import_raw(os.path.join(pv.OUT, "humano_%s.fbx" % sex))
    b = skinned(body)
    top = b[:, 1].max()
    head = b[b[:, 1] > top - 0.25]
    ref = dict(head_bone=arm.matrix_world @ arm.data.bones[HEAD].head_local, top=top,
               cx=(head[:, 0].min() + head[:, 0].max()) / 2)
    for o in new:
        bpy.data.objects.remove(o)
    return ref


def verify(path, ref, joints, hair_checks=True):
    """Re-import check; hair_checks False skips crown height/centre checks (used for accessories)."""
    hair, harm, new = import_raw(path)
    assert any(m.type == "ARMATURE" and m.object == harm for m in hair.modifiers), "hair not skinned"
    missing = [n for n in joints if n not in harm.data.bones]
    assert not missing, ("hair bones missing in the FBX", missing[:3])
    allowed = {HEAD} | set(joints)
    stray = [g.name for g in hair.vertex_groups if g.name not in allowed]
    assert not stray, ("groups other than Head and hair joints", stray[:3])
    for v in hair.data.vertices:
        ws = [g.weight for g in v.groups if g.weight > 0]
        assert 1 <= len(ws) <= MAX_INFLUENCES and abs(sum(ws) - 1) < WEIGHT_SUM, ("weight", v.index, ws)
    hh = harm.matrix_world @ harm.data.bones[HEAD].head_local
    assert (ref["head_bone"] - hh).length < BONE_MATCH, ("Head bone differs", tuple(hh))
    h = skinned(hair)
    rest = np.array([hair.matrix_world @ v.co for v in hair.data.vertices])
    assert np.abs(rest - h).max() < 1e-3, ("skinned hair moved off rest", float(np.abs(rest - h).max()))
    above = h[:, 1].max() - ref["top"]
    if hair_checks:
        assert HAIR_ABOVE_TOP[0] <= above <= HAIR_ABOVE_TOP[1], ("hair top vs head top", above)
        crown = h[h[:, 1] > ref["top"] - 0.06]       # only the crown: side tails make a style lopsided
        hc = (crown[:, 0].min() + crown[:, 0].max()) / 2
        if abs(hc - ref["cx"]) > HAIR_X_CENTRE:      # lopsided styles (side buns) are legitimate: flag, look at the sheet
            print("@@ WARNING %s crown off centre by %.0f mm" % (os.path.basename(path), (hc - ref["cx"]) * 1000))
    out = dict(tris=comun.triangles(hair), above_top_mm=round(float(above) * 1000, 1),
               lowest_y=round(float(h[:, 1].min()), 3), materials=len(hair.data.materials))
    for o in new:
        bpy.data.objects.remove(o)
    return out


# ------------------------------------------------------------------ sheet

def sheet(styles, name, views, centre, span, res, sexes=None, tint=None):
    """Every FBX stem of `styles` (path under pv.OUT without _<sex>.fbx: pelo_<style>, adornos/adorno_<id>) on
    both bodies (or the sex codes in sexes), one tile per (rz, label) of `views`; the view is centred at centre x
    height and spans span x height (ortho). tint: sRGB colour multiplied into the hair (pelo_ stems) like the game."""
    import personajes_galeria as pg
    import personajes_vroid_galeria as pvg
    os.makedirs(pvg.TILES, exist_ok=True)
    tiles = {}
    sexes = [(s, t) for s, t in pg.SEXES if sexes is None or s in sexes]
    for sex, title in sexes:
        body, rig = pvg.open_sex(sex)
        H = pv.SEXES[sex]["height"]
        for style in styles:
            before = set(bpy.data.objects)
            hair_mats = set()
            for stem in style.split("+"):                 # "a+b": several FBX in one tile
                seen = set(bpy.data.objects)
                bpy.ops.import_scene.fbx(filepath=os.path.join(pv.OUT, "%s_%s.fbx" % (stem, sex)))
                if stem.startswith("pelo_"):
                    hair_mats |= {m for o in bpy.data.objects if o not in seen and o.type == "MESH"
                                  for m in o.data.materials}
            label = os.path.basename(style).replace("adorno_", "").replace("pelo_", "")
            new = [o for o in bpy.data.objects if o not in before]
            parts = [o for o in new if o.type == "MESH"]
            turn = bpy.data.objects.new("giro", None)    # the export turned it to +Y; back to the -Y build
            bpy.context.scene.collection.objects.link(turn)
            turn.rotation_euler = (0, 0, math.pi)
            for o in new:
                if o.parent is None:
                    o.parent = turn
            for mt in {m for o in parts for m in o.data.materials}:
                nt = mt.node_tree
                tex = next(n for n in nt.nodes if n.type == "TEX_IMAGE")
                bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
                col = tex.outputs["Color"]
                if tint and mt in hair_mats:
                    mix = nt.nodes.new("ShaderNodeMix")
                    mix.data_type = "RGBA"
                    mix.blend_type = "MULTIPLY"
                    mix.inputs[0].default_value = 1.0
                    a = next(i for i in mix.inputs if i.identifier == "A_Color")
                    b = next(i for i in mix.inputs if i.identifier == "B_Color")
                    nt.links.new(col, a)
                    b.default_value = tuple(comun.srgb_to_linear(x) for x in tint) + (1.0,)
                    col = next(o for o in mix.outputs if o.identifier == "Result_Color")
                    nt.links.new(col, bsdf.inputs["Base Color"])
                nt.links.new(col, bsdf.inputs["Emission Color"])
                bsdf.inputs["Emission Strength"].default_value = pvg.EMIT
                mt.use_backface_culling = False
            bpy.context.view_layer.update()
            snaps = [pg.snapshot(body, "snap")] + [pg.snapshot(o, "snap_pelo") for o in parts]
            a = snaps[0]
            for o in bpy.context.scene.objects:
                o.select_set(o in snaps)
            bpy.context.view_layer.objects.active = a
            bpy.ops.object.join()
            for o in parts:
                o.hide_render = True
            for rz, lab in views:
                p = os.path.join(pvg.TILES, "peinado_%s_%s_%d.png" % (label, sex, rz))
                tiles[(style, sex, rz)] = pg.render_tile(a, Vector((0, 0, centre * H)), rz, span * H, res,
                                                         "%s %s %s" % (label, sex, lab), p)
            for o in new + [turn, a]:
                bpy.data.objects.remove(o)
    rows = [[tiles[(st, s, rz)] for s, _ in sexes for rz, _ in views] for st in styles]
    pg.stitch(rows, os.path.join(pg.GAL, name))


# ------------------------------------------------------------------ main

def build(styles, hairs=True):
    """Fit and export styles and the accessories cut from them; hairs False exports only the accessories
    (styles are then the accessory source styles; hair files and textures untouched)."""
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    tg = {s: target(s) for s in ("m", "f")}
    bases = {base_of(st) for st in styles} | {SIDE_TAILS[st]["tails"] for st in styles if st in SIDE_TAILS}
    src = {st: extract(st, STYLES[st][0], hairs) for st in STYLES if st in bases}
    out = []
    if hairs:
        for st in styles:
            if st in LONG or st in BRAIDED or st in SIDE_TAILS or st in CROWNS:
                src[st] = variant_source(st, base_of(st), src[base_of(st)])
            if st in SIDE_TAILS:
                src[st]["tails"] = src[SIDE_TAILS[st]["tails"]]
                src[st]["tail_mat"] = tail_material(st, src[st]["tails"], src[st]["obj"])
        for st in styles:
            for s in ("m", "f"):
                path, joints, info = fit(st, src[st], tg[s], s)
                out.append((st, s, path, joints, info))
    adornos = [a for a, spec in ADORNOS.items() if spec[2] in styles]
    acc = [(a, s, *fit_adorno(a, src[ADORNOS[a][2]], tg[s], s)) for a in adornos for s in ("m", "f")]
    for v, spec in VINCHAS.items():
        if spec[2] in styles:
            vsrc, outer = vincha_source(v, src[spec[2]])
            print("@@ vincha %s band colour %s" % (v, outer))
            acc += [(v, s, fit_vincha(v, vsrc, src[spec[2]], tg[s], s), []) for s in ("m", "f")]
            # one copy per other style (long copies measured on their base: same crown)
            for st in list(STYLES) + list(LONG):
                base = LONG[st][0] if st in LONG else st
                if base == spec[2]:
                    continue
                if base not in src:
                    src[base] = extract(base, STYLES[base][0], False)
                acc += [("%s_%s" % (v, st), s, fit_vincha(v, vsrc, src[spec[2]], tg[s], s, st, src[base]), [])
                        for s in ("m", "f")]
    if adornos or any(st in BRAIDED or st in SIDE_TAILS for st in styles):
        catalog()
    comun.reset_scene()
    ref = {s: body_reference(s) for s in ("m", "f")}
    for st, s, path, joints, info in out:
        tie = info.pop("tie", None)
        info.update(verify(path, ref[s], joints))
        print("@@ %s %s %s" % (st, s, info))
        if tie:
            print("@@ %s %s" % (os.path.basename(tie), verify(tie, ref[s], joints, hair_checks=False)))
    print("@@ style              sex   tris bones groups below_neck")
    for st, s, path, joints, info in out:
        print("@@ %-18s %s %8d %5d %6d %6.3f" % (st, s, info["tris"], info["hair_bones"], info["spring_groups"],
                                               info["lowest_below_neck"]))
    for a, s, path, joints in acc:
        print("@@ adorno %-20s %s %s" % (a, s, verify(path, ref[s], joints, hair_checks=False)))


def catalog():
    """adornos/adornos.json: offered cut accessories, headbands, braid ties, ribbon bows (id, Spanish name, rarity,
    styles: source styles, or the styles the accessory is tied to)."""
    offered = [a for a in ADORNOS if a not in RESERVED] + list(VINCHAS)
    rows = [dict(id=a, nombre=(ADORNOS.get(a) or VINCHAS[a])[0], rareza=(ADORNOS.get(a) or VINCHAS[a])[1],
                 estilos=adorno_styles(a)) for a in offered]
    rows += [dict(id=t, nombre=BRAID_TIES[t][0], rareza=BRAID_TIES[t][1],
                  estilos=[st for st, b in BRAIDED.items() if b["tie"] == t]) for t in BRAID_TIES]
    rows += [dict(id=b, nombre=spec[0], rareza=spec[1], estilos=list(LAZITOS_ON if b == "lazitos" else LAZOS_GRANDES_ON))
             for b, spec in LAZOS.items()]
    with open(os.path.join(ADORNOS_OUT, "adornos.json"), "w", encoding="utf-8") as f:
        json.dump(rows, f, indent=1, ensure_ascii=False)


def build_lazos():
    """Ribbon bows only (hairs untouched): lazos_grandes seated on every style of LAZOS_GRANDES_ON (common copy on LAZOS_BASE, long and
    braided copies measured on their base), lazitos on coletas and trenzas (weighted on the joint they tie, exported
    with every hair joint of that style); then adornos.json and the re-import checks."""
    comun.reset_scene()
    for coll in (bpy.data.armatures, bpy.data.images):
        for b in list(coll):
            coll.remove(b)
    tg = {s: target(s) for s in ("m", "f")}
    src = {b: extract(b, STYLES[b][0], False) for b in sorted({base_of(st) for st in all_styles()})}
    tmpl = {b: bow_mesh(b) for b in LAZOS}
    small = LAZOS["lazitos"][3]
    out = []

    def export(obj, tgt, joints, tag, sex, info):
        path = os.path.join(ADORNOS_OUT, "adorno_%s_%s.fbx" % (tag, sex))
        skin_export(obj, tgt, joints, path)
        out.append((tag, sex, path, list(joints), info))
    for sex, tgt in tg.items():
        for st in [None] + list(LAZOS_GRANDES_ON):
            base = LAZOS_BASE if st is None else base_of(st)
            tag = "lazos_grandes" + ("" if st is None else "_" + st)
            hair, _, _ = placed(src[base]["obj"], "medida_%s_%s" % (tag, sex), src[base], tgt)
            bvh = bvh_of(hair, tgt["body"])                  # the hair, or the scalp and ears past a short cap
            obj, info = bows(tmpl["lazos_grandes"], "adorno_%s_%s" % (tag, sex), side_seats(bvh, tgt, st), bvh, tgt)
            bpy.data.objects.remove(hair)
            export(obj, tgt, {}, tag, sex, info)
        cs = src["coletas"]
        hair, _, M = placed(cs["obj"], "medida_lazitos_coletas_" + sex, cs, tgt)
        joints = {n: (M @ p, par) for n, (p, par) in cs["joints"].items()}
        obj, info = bows(tmpl["lazitos"], "adorno_lazitos_coletas_" + sex, coleta_seats(joints, small), bvh_of(hair), tgt)
        bpy.data.objects.remove(hair)
        common = obj.copy()                               # the plain adorno_lazitos = the coletas one
        common.data = obj.data.copy()
        bpy.context.scene.collection.objects.link(common)
        common.name = common.data.name = "adorno_lazitos_" + sex
        export(obj, tgt, joints, "lazitos_coletas", sex, info)
        export(common, tgt, joints, "lazitos", sex, info)
        ms = src[BRAIDED["trenzas"]["base"]]            # the braids rebuilt on their base, as fit() does
        hair, k, M = placed(ms["obj"], "medida_lazitos_trenzas_" + sex, ms, tgt)
        joints = {n: (M @ p, par) for n, (p, par) in ms["joints"].items()}
        joints, binfo, tie, _ = braid(hair, joints, tgt, BRAIDED["trenzas"], k)
        obj, info = bows(tmpl["lazitos"], "adorno_lazitos_trenzas_" + sex, tie_seats(binfo["ties"], small),
                         bvh_of(hair, tie), tgt)
        for o in (hair, tie):
            bpy.data.objects.remove(o)
        export(obj, tgt, joints, "lazitos_trenzas", sex, info)
    catalog()
    tris = {b: sum(len(p.vertices) - 2 for p in me.polygons) for b, me in tmpl.items()}
    comun.reset_scene()
    ref = {s: body_reference(s) for s in ("m", "f")}
    print("@@ tris per bow %s" % tris)
    for tag, sex, path, joints, info in out:
        print("@@ adorno %-36s %s %s %s" % (tag, sex, verify(path, ref[sex], joints, hair_checks=False), info))


def lazos_sheets():
    """lazos_grandes on LAZOS_SHEET_STYLES, lazitos on their styles (front, side, back); close-up of the female
    coletas with both, hair tinted BRAID_SHEET_TINT, 3/4 front."""
    rows = ["adornos/adorno_lazos_grandes_%s+pelo_%s" % (st, st) for st in LAZOS_SHEET_STYLES]
    rows += ["adornos/adorno_lazitos_%s+pelo_%s" % (st, st) for st in LAZITOS_ON]
    sheet(rows, "vroid_lazos.png", LAZOS_SHEET_VIEWS, 0.85, 0.42, (260, 260))
    sheet(["adornos/adorno_lazos_grandes_coletas+adornos/adorno_lazitos_coletas+pelo_coletas"], "vroid_lazos_cerca.png",
          ((LAZOS_CLOSE_DEG, "tres cuartos"),), 0.93, 0.2, (480, 480), sexes=("f",), tint=BRAID_SHEET_TINT)


def main():
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    long_only = "largos" in args
    acc_only = "adornos" in args
    if "lazos" in args:
        if "sheet" not in args:
            build_lazos()
        lazos_sheets()
        return
    if "colitas" in args:
        if "sheet" not in args:
            build(list(SIDE_TAILS))
        colitas_sheets()
        return
    if "corona" in args:
        if "sheet" not in args:
            build(list(CROWNS))
        crown_sheets()
        return
    if "trenzas" in args:
        if "sheet" not in args:
            build(list(BRAIDED))
        braid_sheets()
        return
    if "sheet" not in args:
        if acc_only:
            build(sorted({spec[2] for spec in list(ADORNOS.values()) + list(VINCHAS.values())}), hairs=False)
        else:
            build(list(LONG) if long_only else all_styles())
    if not long_only and not acc_only:
        sheet(["pelo_" + s for s in STYLES], "vroid_peinados.png", SHEET_VIEWS, 0.83, 0.62 / 1.7, (240, 240))
    if not long_only:
        # each accessory alone (headbands also on their hair), then the hair it was cut from (and the long
        # copies): nothing floating or missing
        cut = [st for a in ADORNOS for st in adorno_styles(a)]
        vin = [x for v in VINCHAS for x in ("adornos/adorno_" + v, "adornos/adorno_%s+pelo_%s" % (v, VINCHAS[v][2]))]
        sheet(["adornos/adorno_" + a for a in ADORNOS] + vin + ["pelo_" + s for s in cut], "vroid_adornos.png",
              SHEET_VIEWS, 0.83, 0.62 / 1.7, (240, 240))
        # the headband on every style it was copied for (front and side)
        sheet(["adornos/adorno_%s_%s+pelo_%s" % (v, st, st) for v in VINCHAS for st in list(STYLES) + list(LONG)
               if (LONG[st][0] if st in LONG else st) != VINCHAS[v][2]], "vroid_vinchas.png",
              ((0, "frente"), (90, "lado")), 0.96, 0.3 / 1.7, (240, 240))
    if not acc_only:
        sheet(["pelo_" + s for s in LONG], "vroid_peinados_largos.png", LONG_SHEET_VIEWS, 0.76, 0.60, (240, 330))
    if not long_only and not acc_only:
        braid_sheets()
        colitas_sheets()
        crown_sheets()


def braid_sheets():
    """Braided styles with their tie (front, side, back), then a close-up of the female front tinted BRAID_SHEET_TINT."""
    rows = ["adornos/adorno_%s+pelo_%s" % (b["tie"], st) for st, b in BRAIDED.items()]
    sheet(rows, "vroid_trenzas.png", LONG_SHEET_VIEWS, 0.80, 0.40, (240, 300))
    sheet(rows[:1], "vroid_trenzas_cerca.png", ((0, "frente"),), 0.80, 0.30, (440, 560), sexes=("f",),
          tint=BRAID_SHEET_TINT)


def colitas_sheets():
    """Side tail styles with their lazitos (front, side, back), then a 3/4 front close-up of the female tinted
    BRAID_SHEET_TINT."""
    rows = ["adornos/adorno_lazitos_%s+pelo_%s" % (st, st) for st in SIDE_TAILS]
    sheet(rows, "vroid_colitas.png", LONG_SHEET_VIEWS, 0.80, 0.40, (240, 300))
    sheet(rows[:1], "vroid_colitas_cerca.png", ((LAZOS_CLOSE_DEG, "tres cuartos"),), 0.87, 0.28, (480, 480),
          sexes=("f",), tint=BRAID_SHEET_TINT)


def crown_sheets():
    """Crown braid styles (front, side, back), then a 3/4 front close-up of the female tinted BRAID_SHEET_TINT."""
    rows = ["pelo_" + st for st in CROWNS]
    sheet(rows, "vroid_corona.png", LONG_SHEET_VIEWS, 0.80, 0.40, (240, 300))
    sheet(rows[:1], "vroid_corona_cerca.png", ((LAZOS_CLOSE_DEG, "tres cuartos"),), 0.90, 0.24, (480, 480),
          sexes=("f",), tint=BRAID_SHEET_TINT)


if __name__ == "__main__":
    main()
