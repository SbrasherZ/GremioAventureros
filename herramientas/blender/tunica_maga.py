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
import itertools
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
    cenido=0.3,          # m/m taken in under the bust to the belt (author 2026-11-26: straight from the bust it read as pregnant)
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
    # Poly Haven herringbone wool (author 2026-11-25: the linen read matte and dull); its own material name so its
    # maps do not overwrite the base cloth's in texturas/
    fabric=dict(src="poly_wool_herringbone", rep=2.0, nor=2.4, mix=0.6, alb=True, grain=4.0),   # nor 1.6 read flat
    mat="decor_tunica_lana",
)
# Common colours: muted robes, a lighter or warmer trim (sheet only: Unity tints by seed)
ROBES = [(0.30, 0.34, 0.42), (0.24, 0.32, 0.26), (0.36, 0.27, 0.22), (0.38, 0.20, 0.22), (0.33, 0.33, 0.34),
         (0.27, 0.23, 0.33)]
TRIMS = [(0.85, 0.80, 0.68), (0.72, 0.55, 0.30), (0.62, 0.64, 0.66), (0.30, 0.22, 0.17)]
SLITS = (0.50, 0.72, 0.88)          # knee, mid-thigh, hip
HEM_FRONT = 0.48                    # the shorter front ends at the knee
KEYHOLE = dict(z=(1.31, 1.385), w=0.018)


LENGTHS = (0.13, 0.30, 0.48, 0.62, 0.80)     # ankle, mid-calf, knee, over the knee, short (worn over a civil skirt)
SHORT_SLEEVE = dict(bone="UpperArm", cut=0.13, rows=0)      # cut halfway down the upper arm, no bell
# sleeves (author 2026-11-25: «mangas largas pegadas al cuerpo, y sin mangas, como musculosas», for women and men; with
# these the wearer can add civil clothes, gloves...): bell, the blouse's puffed long ones, long close to the arm (cut at
# the wrist, no ruffles), short, none
SLEEVES = ("campana", "larga", "ceñida", "corta", "sin")
FIT_SLEEVE = dict(bone="LowerArm", cut=0.20, rows=0)        # cut at the wrist: the blouse's cuff ruffles go
FIT_SLEEVE_OFF = 0.006                                      # m over the arm skin at most
SLEEVELESS_SHARE = 0.5                                      # faces all of whose vertices weigh more on the arm go


def _sleeves(st, kind):
    if kind == "larga":
        del st["sleeve"]
    elif kind == "corta":
        st["sleeve"] = SHORT_SLEEVE
    elif kind == "ceñida":
        st["sleeve"], st["fit_sleeves"] = FIT_SLEEVE, FIT_SLEEVE_OFF
    elif kind == "sin":
        del st["sleeve"]
        st["sleeveless"] = SLEEVELESS_SHARE


def _lum(c):
    return 0.2126 * c[0] + 0.7152 * c[1] + 0.0722 * c[2]


def _combos_f():
    """Every female variant, colour aside (author 2026-11-25: «la semilla tiene que modificar casi todo»; the cap is
    how many there are): length, slits, a shorter front (long ones), sleeves (bell, the blouse's long ones, short),
    keyhole, collar band, double stripe, stitched line, placket (not with the keyhole) with or without buttons, waist
    (cord, belt, sash, none), brooch (not with buttons), stole."""
    out = []
    for hem in LENGTHS:
        slits = [z for z in SLITS if z > hem + 0.15] + [-1.0]          # -1: closed all the way
        for slit, front, sleeve, key, cu, do, bo in itertools.product(
                slits, (None, HEM_FRONT) if hem < 0.2 else (None,), SLEEVES, (False, True),
                (False, True), (False, True), (False, True)):
            for pl in ((False,) if key else (False, True)):
                for bu, waist, st_ in itertools.product((False, True) if pl else (False,),
                                                        ("cordon", "cinturon", "faja", None) + adornos.WAISTS, (False, True)):
                    for br in ((False,) if bu else (False, True)):
                        out.append((hem, slit, front, sleeve, key, cu, do, bo, pl, bu, waist, br, st_))
    return out


def _make_f(c, seed):
    hem, slit, front, sleeve, key, cu, do, bo, pl, bu, waist, br, stole = c
    rc = random.Random(seed)            # sheet colours only: the tailor picks them (Unity tints by slot)
    st = dict(BASE, hem_z=hem, slit_z=slit, colour=rc.choice(ROBES))
    if front:
        st["hem_front"] = front
    _sleeves(st, sleeve)
    if key:
        st["keyhole"] = KEYHOLE
    edges = ["ruedo", "puno"] + [e for e, on in (("cuello", cu), ("doble", do), ("bordado", bo), ("ojo", key),
                                                  ("frente", pl)) if on]
    trims = [t for t in TRIMS if abs(_lum(t) - _lum(st["colour"])) > 0.2] or TRIMS      # trims that read on the robe
    return st, dict(trim=tuple(edges), cord=waist == "cordon", belt=waist == "cinturon", sash=waist == "faja",
                    buttons=bu, brooch=br, stole=stole, trim_colour=rc.choice(trims), length=hem, sleeves=sleeve,
                    waist=waist if waist in adornos.WAISTS else None, waist_colour=rc.choice(ROBES))


F_BASE = (0.13, 0.72, None, "campana", False, True, True, False, False, False, "cordon", True, False)


# Male (author 2026-11-25, refs Rudeus of Mushoku Tensei, Heiter of Frieren: straight, broad shoulders, no skin): to
# mid-shin, little flare, closed with slits or open at the front from the waist (trousers show, not legs), narrower
# bells, trim down the front, a leather belt with pouches or a cord, a brooch. Heights are humano_m's.
MALE = dict(cenido=0.0, back_weld=0.05, hem_z=0.30, flare=0.07, gores=6, gore_amp=0.015, nipple=0.0, colour=(0.28, 0.24, 0.20))
MALE_SLEEVE = dict(r_out=0.085, shape=1.4, length=0.31)
MALE_ROBES = [(0.28, 0.24, 0.20), (0.16, 0.17, 0.20), (0.24, 0.27, 0.30), (0.20, 0.25, 0.20), (0.30, 0.18, 0.17),
              (0.34, 0.33, 0.31)]
MALE_SLITS = (0.58, 0.78)           # knee, mid-thigh (humano_m)
MALE_LENGTHS = (0.30, 0.15, 0.48)   # mid-shin, ankle, under the knee (humano_m)
MALE_FRONT_OPEN = 0.92              # open from just under the waist


def _combos_m():
    """Every male variant, colour aside: cut (closed with knee slits, open front, mid-thigh slits), length, sleeves
    (bell or the blouse's long ones), collar band, double stripe, placket (not with the open front) with or without
    buttons, belt or cord, brooch (not with buttons), stole."""
    out = []
    for cut, hem, sleeve, cu, do in itertools.product(range(3), MALE_LENGTHS, SLEEVES, (False, True),
                                                      (False, True)):
        for pl in ((False,) if cut == 1 else (False, True)):
            for bu, belt, stole in itertools.product((False, True) if pl else (False,), (False, True), (False, True)):
                for br in ((False,) if bu else (False, True)):
                    out.append((cut, hem, sleeve, cu, do, pl, bu, belt, br, stole))
    return out


def _make_m(c, seed):
    cut, hem, sleeve, cu, do, pl, bu, belt, br, stole = c
    rc = random.Random(seed)
    st = dict(BASE, **MALE)
    st.update(sleeve=dict(BASE["sleeve"], **MALE_SLEEVE), hem_z=hem, colour=rc.choice(MALE_ROBES),
              slit_z=MALE_SLITS[1] if cut == 2 else MALE_SLITS[0])
    if cut == 1:
        st["front_open"] = MALE_FRONT_OPEN
    _sleeves(st, sleeve)
    edges = ["ruedo", "puno"] + [e for e, on in (("cuello", cu), ("doble", do), ("frente", pl)) if on]
    trims = [t for t in TRIMS if abs(_lum(t) - _lum(st["colour"])) > 0.2] or TRIMS
    return st, dict(trim=tuple(edges), cord=not belt, belt=belt, buttons=bu, brooch=br, stole=stole,
                    trim_colour=rc.choice(trims), length=hem, sleeves=sleeve)


M_BASE = (0, 0.30, "campana", True, True, True, True, True, False, True)


# Seeds: every variant the rules give (colour aside), in one fixed shuffled order, seed 0 the base one; the cap is
# their number (author 2026-11-25: «si tiene 23.000 variaciones, el límite es 23.000»; the tailor is told how many there
# are and which seed came out, then picks the colours). seed % cap.
_ORDER = {}


def _order(combos, base):
    key = combos.__name__
    if key not in _ORDER:
        allc = combos()
        assert len(set(allc)) == len(allc) and base in allc
        random.Random(20261125).shuffle(allc)
        allc.remove(base)
        _ORDER[key] = [base] + allc
    return _ORDER[key]


def seeds(male=False):
    """How many variants the piece has (the seed cap)."""
    return len(_order(_combos_m, M_BASE) if male else _order(_combos_f, F_BASE))


def variant(seed):
    o = _order(_combos_f, F_BASE)
    return _make_f(o[seed % len(o)], seed % len(o))


def variant_m(seed):
    o = _order(_combos_m, M_BASE)
    return _make_m(o[seed % len(o)], seed % len(o))


def decorate(deco, seed=0, male=False):
    def post(body, rig, ob):
        adornos.wrinkle(ob.data.materials[0])        # fine wrinkles in the cloth's normal map
        adornos.trim(ob, deco["trim"], deco["trim_colour"])
        if deco["cord"]:
            adornos.cord(ob, deco["trim_colour"])
        if deco.get("belt"):
            adornos.belt(ob)
        if deco.get("sash"):
            adornos.sash(ob, deco["trim_colour"])
        if deco.get("waist"):
            adornos.waist(ob, deco["waist"], deco["waist_colour"], deco["trim_colour"])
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
        ob["semilla"], ob["variantes"] = seed % seeds(male), seeds(male)    # the tailor sees both when it is made
        ob["colores"] = ",".join(m.name for m in ob.data.materials)        # one tint slot each
        ob["adornos"] = "+".join(list(deco["trim"]) + ["cordon"] * deco["cord"] + ["cinturon"] * deco.get("belt", False)
                                 + ["broche"] * deco["brooch"] + ["botones"] * deco.get("buttons", False)
                                 + ["estola"] * deco.get("stole", False) + ["faja"] * deco.get("sash", False)
                                 + [deco.get("waist")] * bool(deco.get("waist")))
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
    tb.POST = decorate(deco, seed, male)
    print("variante %d: tajos %.2f, frente %s, ojo %s, adornos %s" % (seed, st["slit_z"], st.get("hem_front", "-"),
                                                                     "si" if "keyhole" in st else "no", deco))


def variants(seeds, male=False, name=None, setup_fn=None, prep=None, tag="tunica"):
    """Quick builds (basis drape only, no bust keys) of several seeds: arms down front, three-quarter, back, walk.
    setup_fn / prep (body before the tiles: painted civil clothes) / tag let other garments use it (abrigo_mago.py)."""
    rows = []
    tiles = os.path.join(tb.ap.OUT, "_tiles_%s_variantes" % tag + ("_m" if male else ""))
    os.makedirs(tiles, exist_ok=True)
    for sd in seeds:
        (setup_fn or setup)(sd, male)
        body, rig = tb.pg.open_sex(tb.SEX)
        ob = tb.build(body, rig, tb.ST, keys=False)
        tb.POST(body, rig, ob)
        if prep:
            prep(body)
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
    tb.pg.stitch(rows, os.path.join(tb.pg.GAL, name or "tunica_maga_%svariantes.png" % ("m_" if male else "")))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "variantes" in args:
        sys.stdout.reconfigure(line_buffering=True)
        sd = [int(a) for a in args if a.isdigit()] or [0, 1, 2, 3]
        variants(sd, male="hombre" in args, name="lejanas" in args and "tunica_maga_%slejanas.png" % ("m_" if "hombre" in args else ""))
    else:
        setup(int(args[args.index("seed") + 1]) if "seed" in args else 0, male="hombre" in args)
        tb.main(args)
