"""Mage tunics, Common (author 2026-11-24: "tunica cerrada para empezar", the open coat comes later; 2026-11-25: "aunque
sea una armadura comun ponle alguna decoración de mago", "que se les vea las piernas", and many Common light armours,
not one per rarity: every cut and decoration is a seed variant). The base cloth (tela_base.py, same fit, drape and
keys) cut long and closed, bell sleeves from the elbow, and by seed: side slits to the knee, mid-thigh or hip, a
shorter front, a keyhole under the collar, a coloured trim (hem and slits, cuffs, collar), a cord with tassels, a
brooch. Plain linen and no magic: runes start at Uncommon (DECISIONES 2026-11-24, one fibre one rarity). The colour
is the Unity tint by seed; the sheet uses the variant's.

    blender --background --factory-startup --python tunica_maga.py -- [seed N] [quick nosheet nomeasure save | sheetonly]
    blender --background --factory-startup --python tunica_maga.py -- variantes [seeds...]

Out: salida/Armaduras/tunica_maga_f[_vN].blend (with `save`), docs/galeria/personajes/tunica_maga_f[_vN].png,
tunica_maga_variantes.png.
"""
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402

import adornos  # noqa: E402
import tela_base as tb  # noqa: E402

BASE = dict(
    tb.ST,
    hem_z=0.13,          # the drape's slack lengthens the skirt ~4 cm: the hem ends over the ankle
    slit_z=0.72,         # side slits from mid-thigh down (author 2026-11-25: legs show; from the knee it read as a nun)
    flare=0.14,          # m of radius per m down (A-line)
    gores=8,             # skirt panels: each is wider at the hem, the sim turns that into folds
    gore_amp=0.025,      # m of radius the panel adds at the hem, as a cos wave around the skirt
    back_weld=0.03,      # the source blouse's back opening: welded up to this gap (0.015 left a crumple at the waist)
    skirt_cols=72,       # Unity Cloth simulates every vertex: keep the long skirt light
    skirt_dz=0.02,
    sleeve=dict(
        cut=0.03,        # m past the elbow (LowerArm head) where the fitted sleeve ends
        length=0.30,     # m from the cut to the cuff (past the wrist, over half the hand)
        r_out=0.11,      # cuff radius on the outer side
        r_in=0.025,      # m over the cut on the inner side (toward the hip with the arms down; 0.012: the thumb poked)
        outer=1.0,       # exponent of the outer-side share around the cuff
        shape=1.6,       # radius grows as f ** shape down the sleeve (a bell, not a cone)
        rows=16,
        free=0.15,       # libre 0 up to this share of the sleeve, 1 at the cuff
    ),
    colour=(0.30, 0.34, 0.42),     # sheet only (dusty blue); Unity tints by seed
    nipple=0.3,
)
# Common colours: muted robes, a lighter or warmer trim (sheet only: Unity tints by seed)
ROBES = [(0.30, 0.34, 0.42), (0.24, 0.32, 0.26), (0.36, 0.27, 0.22), (0.38, 0.20, 0.22), (0.33, 0.33, 0.34),
         (0.27, 0.23, 0.33)]
TRIMS = [(0.85, 0.80, 0.68), (0.72, 0.55, 0.30), (0.62, 0.64, 0.66), (0.30, 0.22, 0.17)]
SLITS = (0.50, 0.72, 0.88)          # knee, mid-thigh, hip
HEM_FRONT = 0.48                    # the shorter front ends at the knee
KEYHOLE = dict(z=(1.31, 1.385), w=0.018)


def variant(seed):
    """Seed 0: mid-thigh slits, trim on hem, cuffs and collar, cord and brooch. Others walk the cuts and colours in
    turn (with seeds 1-5 random.Random gave two greys, two browns and no keyhole) and draw the rest."""
    if seed == 0:
        return dict(BASE), dict(trim=("ruedo", "puno", "cuello"), cord=True, brooch=True, trim_colour=TRIMS[0])
    r = random.Random(seed * 7919 + 13)
    cut = (seed - 1) % 4          # 0 knee slits, 1 hip slits, 2 shorter front, 3 mid-thigh + keyhole
    st = dict(BASE, slit_z=(SLITS[0], SLITS[2], SLITS[1], SLITS[1])[cut], colour=ROBES[seed % len(ROBES)])
    if cut == 2:
        st["hem_front"] = HEM_FRONT
    if cut == 3 or r.random() < 0.2:
        st["keyhole"] = KEYHOLE
    edges = [e for e in ("ruedo", "puno", "cuello") if r.random() < 0.75] or ["ruedo"]
    if "keyhole" in st:
        edges.append("ojo")
    deco = dict(trim=tuple(edges), cord=r.random() < 0.7, brooch=r.random() < 0.6, trim_colour=TRIMS[(seed * 3) % len(TRIMS)])
    return st, deco


# Male (author 2026-11-25, refs Rudeus of Mushoku Tensei, Heiter of Frieren: straight, broad shoulders, no skin): to
# mid-shin, little flare, closed with slits or open at the front from the waist (trousers show, not legs), narrower
# bells, trim down the front, a leather belt with pouches or a cord, a brooch. Heights are humano_m's.
MALE = dict(back_weld=0.05, hem_z=0.30, flare=0.07, gores=6, gore_amp=0.015, nipple=0.0, colour=(0.28, 0.24, 0.20))
MALE_SLEEVE = dict(r_out=0.085, shape=1.4, length=0.31)
MALE_ROBES = [(0.28, 0.24, 0.20), (0.16, 0.17, 0.20), (0.24, 0.27, 0.30), (0.20, 0.25, 0.20), (0.30, 0.18, 0.17),
              (0.34, 0.33, 0.31)]
MALE_SLITS = (0.58, 0.78)           # knee, mid-thigh (humano_m)
MALE_FRONT_OPEN = 0.92              # open from just under the waist


def variant_m(seed):
    """Seed 0: closed, knee slits, a placket with buttons, a stole, trim on hem, cuffs and collar with a second stripe, belt with pouches. Others walk the cuts (knee slits, open front, mid-thigh slits) and colours in
    turn and draw the rest (author 2026-11-25: without these the male robe read flat)."""
    st = dict(BASE, **MALE, sleeve=dict(BASE["sleeve"], **MALE_SLEEVE), slit_z=MALE_SLITS[0])
    if seed == 0:
        return st, dict(trim=("ruedo", "puno", "cuello", "frente", "doble"), cord=False, belt=True,
                        brooch=False, buttons=True, stole=True, trim_colour=TRIMS[0])
    r = random.Random(seed * 7919 + 13)
    cut = (seed - 1) % 3
    st["colour"] = MALE_ROBES[seed % len(MALE_ROBES)]
    st["slit_z"] = MALE_SLITS[1] if cut == 2 else MALE_SLITS[0]
    if cut == 1:
        st["front_open"] = MALE_FRONT_OPEN
    edges = ["ruedo", "puno"] + [e for e in ("cuello", "doble") if r.random() < 0.6]
    placket = cut != 1 and r.random() < 0.7          # an open front has its own trimmed edges
    if placket:
        edges.append("frente")
    buttons = placket and r.random() < 0.6
    belt = r.random() < 0.6
    deco = dict(trim=tuple(edges), cord=not belt, belt=belt, buttons=buttons, brooch=not buttons and r.random() < 0.5,
                stole=r.random() < 0.5, trim_colour=TRIMS[(seed * 3) % len(TRIMS)])
    return st, deco


def decorate(deco):
    def post(body, rig, ob):
        adornos.trim(ob, deco["trim"], deco["trim_colour"])
        if deco["cord"]:
            adornos.cord(ob, deco["trim_colour"])
        if deco.get("belt"):
            adornos.belt(ob)
        if deco["brooch"]:
            adornos.brooch(ob)
        if "cuello" in deco["trim"]:
            adornos.collar(ob, deco["trim_colour"])
        if "frente" in deco["trim"]:
            adornos.placket(ob, deco["trim_colour"])
        if deco.get("buttons"):
            adornos.buttons(ob)
        if deco.get("stole"):
            adornos.stole(ob, deco["trim_colour"])
        ob["adornos"] = "+".join(list(deco["trim"]) + ["cordon"] * deco["cord"] + ["cinturon"] * deco.get("belt", False)
                                 + ["broche"] * deco["brooch"] + ["botones"] * deco.get("buttons", False)
                                 + ["estola"] * deco.get("stole", False))
    return post


def setup(seed, male=False):
    if male:
        tb.use_male()
    st, deco = (variant_m if male else variant)(seed)
    tb.NAME = "tunica_maga_" + ("m" if male else "f") + ("_v%d" % seed if seed else "")
    tb.SHEET = os.path.join(tb.pg.GAL, tb.NAME + ".png")
    tb.TILES = os.path.join(tb.ap.OUT, "_tiles_" + tb.NAME)
    tb.FRAME = (0.86 * tb.ZK, 1.78 * tb.ZK)
    tb.ST = st
    tb.POST = decorate(deco)
    print("variante %d: tajos %.2f, frente %s, ojo %s, adornos %s" % (seed, st["slit_z"], st.get("hem_front", "-"),
                                                                     "si" if "keyhole" in st else "no", deco))


def variants(seeds, male=False):
    """Quick builds (basis drape only, no bust keys) of several seeds: arms down front, three-quarter, back, walk."""
    rows = []
    tiles = os.path.join(tb.ap.OUT, "_tiles_tunica_variantes" + ("_m" if male else ""))
    os.makedirs(tiles, exist_ok=True)
    for sd in seeds:
        setup(sd, male)
        body, rig = tb.pg.open_sex(tb.SEX)
        ob = tb.build(body, rig, tb.ST, keys=False)
        tb.POST(body, rig, ob)
        body.hide_render = False
        tb.pp.review_light()
        row = []
        for i, (lab, fn, rz) in enumerate((("frente", None, 0), ("tres cuartos", None, -35), ("espalda", None, 180),
                                           ("paso", tb.al.pose_walk, -35))):
            tb.pg.reset_pose(rig)
            tb.fp.arms_down(rig, 1.0)
            if fn:
                tb.pg.reset_pose(rig)
                fn(rig, tb.kpose())
            row.append(tb.ap.tile(rig, rz, "semilla %d %s" % (sd, lab), os.path.join(tiles, "s%d_%d.png" % (sd, i)),
                                  *tb.FRAME))
        rows.append(row)
    tb.pg.stitch(rows, os.path.join(tb.pg.GAL, "tunica_maga_%svariantes.png" % ("m_" if male else "")))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "variantes" in args:
        sys.stdout.reconfigure(line_buffering=True)
        variants([int(a) for a in args if a.isdigit()] or [0, 1, 2, 3], male="hombre" in args)
    else:
        setup(int(args[args.index("seed") + 1]) if "seed" in args else 0, male="hombre" in args)
        tb.main(args)
