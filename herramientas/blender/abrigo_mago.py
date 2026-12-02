"""Mage coats, Uncommon (author 2026-11-25: «más vistoso y de mejor calidad», «algo similar a Rudeus, abierto con
más ropas abajo», «capucha sí, con opción en inventario de colocársela; forro sí, runas sí»). The Common tunic
(tunica_maga.py, same base cloth, drape, keys and decorations) in silk, opened down the front from the collar
(the opening widens downward and shows the civil clothes under it), lapels over the cut with embroidered runes, a
lining of another colour, and a hood. Silk: the Uncommon fibre (DECISIONES 2026-11-24, one fibre one rarity).

    blender --background --factory-startup --python abrigo_mago.py -- [seed N] [quick nosheet nomeasure save]
    blender --background --factory-startup --python abrigo_mago.py -- variantes [seeds...]
"""
import itertools
import os
import random
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import adornos  # noqa: E402
import tunica_maga as tm  # noqa: E402

tb = tm.tb
# Poly Haven satin as silk; rougher than the trims' satin (0.22-0.45 over a whole coat read as latex)
SILK = dict(src="rough_linen", rep=3.0, nor=1.8, mix=0.45, grain=2.5, rough=(0.45, 0.75))   # satin scan: plastic
BASE_U = dict(tm.BASE, fabric=SILK, mat="decor_abrigo_seda", slit_z=-1.0, colour=(0.12, 0.14, 0.26))
OPEN = dict(w0=0.04, spread=0.05)        # half width of the opening at the collar top, widening per m down (0.012: the
                                         # lapels met on the chest and read as a placket)
CIVIL = dict(top=(0.92, 0.92, 0.94), bottom=(0.16, 0.16, 0.20))     # painted civil clothes, sheets only


LENGTHS = (0.13, 0.30, 0.48)              # ankle, mid-calf, knee (humano_f; x ZK for him)
OPENINGS = (dict(w0=0.04, spread=0.05), dict(w0=0.06, spread=0.08))     # narrow, wide
LAPEL_W = (0.05, 0.07)
ROBES = [(0.12, 0.14, 0.26), (0.10, 0.20, 0.16), (0.26, 0.10, 0.12), (0.18, 0.18, 0.20), (0.22, 0.16, 0.10),
         (0.20, 0.12, 0.24)]
LININGS = [(0.72, 0.55, 0.30), (0.62, 0.10, 0.12), (0.85, 0.80, 0.68), (0.20, 0.35, 0.55)]
THREADS = [(0.95, 0.82, 0.45), (0.90, 0.90, 0.92), (0.60, 0.85, 0.95)]      # gold, silver, pale blue rune thread


HIGH_LOW = 0.32      # her front hem this much above the back (author 2026-11-26: more for her; capped at mid-thigh)
HIGH_LOW_MAX = 0.62


def _combos(male=False):
    """Every Uncommon coat, colour aside: length, sleeves, opening, lapel width, double stripe, stitched line, waist,
    and for her a short front (high-low hem) and a clasp with a gem; her waist may be a laced corset.
    Hood, lining and rune lapels always (they are what makes it Uncommon)."""
    # her: every adornos.WAISTS style ("corse" here is the coat's own wide laced one)
    waists = ("faja", "cinturon", "cordon", None) + (() if male else adornos.WAISTS)
    her = ((False,), (False,)) if male else ((False, True), (False, True))
    return list(itertools.product(LENGTHS, tm.SLEEVES, range(len(OPENINGS)), range(len(LAPEL_W)), (False, True),
                                  (False, True), waists, *her))


BASE_COMBO = (0.13, "campana", 0, 0, True, False, "faja", False, False)
BASE_COMBO_F = (0.13, "campana", 0, 0, True, False, "corse", True, True)     # her seed 0 shows the new pieces


def _order(male=False):
    if not hasattr(_order, "o"):
        _order.o = {}
    if male not in _order.o:
        allc = _combos(male)
        random.Random(20261125).shuffle(allc)
        base = BASE_COMBO if male else BASE_COMBO_F
        allc.remove(base)
        _order.o[male] = [base] + allc
    return _order.o[male]


def seeds(male=False):
    return len(_order(male))


def variant(seed, male=False):
    o = _order(male)
    seed %= len(o)
    hem, sleeve, op, lw, do, bo, waist, high_low, has_clasp = o[seed]
    rc = random.Random(seed)
    st = dict(BASE_U, hem_z=hem * (tb.NECK_M / tb.NECK_F if male else 1.0), colour=rc.choice(ROBES))
    if high_low:
        st["hem_front"] = min(hem + HIGH_LOW, HIGH_LOW_MAX)
    if male:
        st.update(back_weld=tm.MALE["back_weld"], flare=tm.MALE["flare"], gores=tm.MALE["gores"],
                  gore_amp=tm.MALE["gore_amp"], nipple=0.0, sleeve=dict(BASE_U["sleeve"], **tm.MALE_SLEEVE))
    tm._sleeves(st, sleeve)
    trims = [t for t in tm.TRIMS if abs(tm._lum(t) - tm._lum(st["colour"])) > 0.2] or tm.TRIMS
    deco = dict(trim=tuple(["ruedo", "puno"] + ["doble"] * do + ["bordado"] * bo), cord=waist == "cordon",
                belt=waist == "cinturon", sash=waist == "faja", open=OPENINGS[op], lapel=LAPEL_W[lw],
                trim_colour=rc.choice(trims), lining=rc.choice(LININGS), thread=rc.choice(THREADS), sleeves=sleeve,
                length=hem, corset=waist == "corse", clasp=has_clasp, high_low=high_low,
                waist=waist if waist in adornos.WAISTS and waist != "corse" else None)
    return st, deco


def decorate(deco, seed=0, male=False):
    def post(body, rig, ob):
        adornos.wrinkle(ob.data.materials[0])        # fine wrinkles in the cloth's normal map
        P = np.array([v.co for v in ob.data.shape_keys.key_blocks[0].data])
        nf, nk = ob["n_cuerpo"], ob["n_falda"]
        top = P[:nf][np.abs(P[:nf, 0]) < 0.06, 2].max()
        skirt_top = P[nf:nk, 2].max()
        o = deco["open"]
        adornos.open_front(ob, o["w0"], o["spread"], top)
        adornos.trim(ob, deco["trim"], deco["trim_colour"])
        adornos.LAPEL["w"] = deco["lapel"]
        adornos.lapels(ob, o["w0"], o["spread"], top, skirt_top - 0.02, deco["lining"], deco["thread"])
        if deco["sash"]:
            adornos.sash(ob, deco["trim_colour"])
        if deco["belt"]:
            adornos.belt(ob)
        if deco["cord"]:
            adornos.cord(ob, deco["trim_colour"])
        if deco["corset"]:
            adornos.corset(ob, deco["lining"], deco["trim_colour"])
        if deco["waist"]:
            adornos.waist(ob, deco["waist"], deco["lining"], deco["trim_colour"])
        if deco["clasp"]:
            adornos.clasp(ob, deco["lining"])
        adornos.hood_down(ob, deco["trim_colour"], deco["lining"])
        adornos.lining(ob, deco["lining"])       # the coat's inside (Blender; Unity: a two-sided shader)
        adornos.hood_up(ob, rig, deco["trim_colour"], deco["lining"])
        ob["semilla"], ob["variantes"] = seed % seeds(male), seeds(male)
        ob["colores"] = ",".join(m.name for m in ob.data.materials)
        ob["rareza"] = "PocoComun"
    return post


def setup(seed, male=False):
    if male:
        tb.use_male()
    st, deco = variant(seed, male)
    tb.NAME = "abrigo_mago_" + ("m" if male else "f") + ("_v%d" % seed if seed else "")
    tb.SHEET = os.path.join(tb.pg.GAL, tb.NAME + ".png")
    tb.TILES = os.path.join(tb.ap.OUT, "_tiles_" + tb.NAME)
    tb.FRAME = (0.86 * tb.ZK, 1.78 * tb.ZK)
    tb.ST = st
    tb.POST = decorate(deco, seed, male)
    print("abrigo %d: %s" % (seed, {k: deco[k] for k in ("sleeves", "length", "trim", "sash", "belt", "cord", "corset", "clasp", "high_low")}))
    return st, deco


# painted civil clothes, sheets only (z ranges in humano_f heights x ZK; |x| keeps the hands out): a light top and a
# dark skirt for her, a light shirt and long dark trousers for him (author: the male mage shows no leg)
CIVIL_F = dict(top=(0.93, 1.40, 0.17), bottom=(0.62, 0.93, 0.19))
CIVIL_M = dict(top=(0.90, 1.40, 0.17), bottom=(0.06, 0.90, 0.17))


def paint_civil(body):
    """Sheets only: civil clothes painted in the body's skin material by height (whole faces left jagged edges)."""
    cv = CIVIL_M if tb.SEX == "m" else CIVIL_F
    for m in body.data.materials:
        if not (m and m.name.endswith("SKIN") and "Face" not in m.name):
            continue
        nt = m.node_tree
        bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
        link = bsdf.inputs["Base Color"].links
        col = link[0].from_socket if link else None
        geo = nt.nodes.new("ShaderNodeNewGeometry")
        sep = nt.nodes.new("ShaderNodeSeparateXYZ")
        nt.links.new(geo.outputs["Position"], sep.inputs[0])

        def mask(z0, z1, xm):
            parts = []
            for op, a, b in (("GREATER_THAN", sep.outputs["Z"], z0 * tb.ZK), ("LESS_THAN", sep.outputs["Z"], z1 * tb.ZK)):
                n = nt.nodes.new("ShaderNodeMath")
                n.operation = op
                nt.links.new(a, n.inputs[0])
                n.inputs[1].default_value = b
                parts.append(n)
            ab = nt.nodes.new("ShaderNodeMath")
            ab.operation = "ABSOLUTE"
            nt.links.new(sep.outputs["X"], ab.inputs[0])
            lt = nt.nodes.new("ShaderNodeMath")
            lt.operation = "LESS_THAN"
            nt.links.new(ab.outputs[0], lt.inputs[0])
            lt.inputs[1].default_value = xm * tb.ZK
            out = parts[0]
            for n in (parts[1], lt):
                mul = nt.nodes.new("ShaderNodeMath")
                mul.operation = "MULTIPLY"
                nt.links.new(out.outputs[0], mul.inputs[0])
                nt.links.new(n.outputs[0], mul.inputs[1])
                out = mul
            return out
        for key, rgb in (("top", CIVIL["top"]), ("bottom", CIVIL["bottom"])):
            mx = nt.nodes.new("ShaderNodeMix")
            mx.data_type = "RGBA"
            nt.links.new(mask(*cv[key]).outputs[0], mx.inputs["Factor"])
            if col is not None:
                nt.links.new(col, mx.inputs[6])
            else:
                mx.inputs[6].default_value = bsdf.inputs["Base Color"].default_value
            mx.inputs[7].default_value = rgb + (1.0,)
            col = mx.outputs[2]
        nt.links.new(col, bsdf.inputs["Base Color"])


SHEET_HAIR = dict(f="media_melena", m="despeinado")      # hairstyles on the sheets (author: «no se ve el pelo»)
HAIR_TINT = (0.35, 0.18, 0.08)                           # the game tints the grey hair maps; brown on the sheets


def sheet_hair(body, style=None):
    """Sheets only: a VRoid hairstyle (pelos_vroid.py output) on the head in its rest pose, turning with the rig.
    Loaded like pelos_vroid.sheet: with its own armature (without it the mesh lost its bangs), the export's +Y
    turned back to -Y."""
    import math
    rig = body.parent or next(o for o in bpy.data.objects if o.type == "ARMATURE")
    path = os.path.join(tb.ap.OUT, "..", "Personajes", "pelo_%s_%s.fbx" % (style or SHEET_HAIR[tb.SEX], tb.SEX))
    before = set(bpy.data.objects)
    bpy.ops.import_scene.fbx(filepath=os.path.normpath(path))
    new = [o for o in bpy.data.objects if o not in before]
    turn = bpy.data.objects.new("giro_pelo", None)
    bpy.context.scene.collection.objects.link(turn)
    turn.rotation_euler = (0, 0, math.pi)
    bpy.context.view_layer.update()
    keep = turn.matrix_world.copy()
    # on the Head bone, not the rig object: in the guard pose the head turns and the hair stayed where it was
    turn.parent, turn.parent_type, turn.parent_bone = rig, "BONE", "Head"
    bpy.context.view_layer.update()
    turn.matrix_world = keep
    for o in new:
        if o.parent is None:
            o.parent = turn
    for mat in {m for o in new if o.type == "MESH" for m in o.data.materials}:
        nt = mat.node_tree if mat and mat.use_nodes else None
        bsdf = nt and next((n for n in nt.nodes if n.type == "BSDF_PRINCIPLED"), None)
        if bsdf:
            mix = nt.nodes.new("ShaderNodeMix")
            mix.data_type, mix.blend_type = "RGBA", "MULTIPLY"
            mix.inputs["Factor"].default_value = 1.0
            if bsdf.inputs["Base Color"].links:
                nt.links.new(bsdf.inputs["Base Color"].links[0].from_socket, mix.inputs[6])
            mix.inputs[7].default_value = HAIR_TINT + (1.0,)
            nt.links.new(mix.outputs[2], bsdf.inputs["Base Color"])


def sheet_prep(body):
    paint_civil(body)
    sheet_hair(body)


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    male = "hombre" in args
    if "variantes" in args:
        sys.stdout.reconfigure(line_buffering=True)
        tm.variants([int(a) for a in args if a.isdigit()] or [0, 1, 2, 3], male=male,
                    name="abrigo_mago_%svariantes.png" % ("m_" if male else ""), setup_fn=setup, prep=sheet_prep,
                    tag="abrigo")
    else:
        setup(int(args[args.index("seed") + 1]) if "seed" in args else 0, male=male)
        post = tb.POST
        tb.POST = lambda body, rig, ob: (post(body, rig, ob), sheet_prep(body))     # civil clothes and hair too
        tb.main(args)
