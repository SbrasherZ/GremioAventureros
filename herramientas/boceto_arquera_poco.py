# Sketch sheet: the elven archer's Uncommon cloth armour, base (seed 0) and other seeds, from the anime references
# (docs/investigacion/arqueras_anime_referencias.md). Reuses the helpers of boceto_arquera.py.
#   python herramientas/boceto_arquera_poco.py <folder for the svg/html/png>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import cr, sym, poly, mirror, shape, head, render, INK, SKIN, LEATHER, LEATHER_D, HAIR_F  # noqa: E402
from boceto_arquera import hem, leaf_clasp, vine, man  # noqa: E402

# Seed 0 of the Uncommon. Materials of the base, kept by every seed: fine linen, gauze, cream trim with a vine
# embroidered on it, cloth cord and tassels, leather bracers, belt and boots, the green-brass leaf clasp.
BASE = dict(top="halter", sleeves="gauze", skirt="two_layer", sash=True, cape="one_shoulder", scarf=False, gorget=False, tabard=False, tassels=False)


def trimmed(d, fill, pal, sw=2):
    """A cloth piece with its contrast trim: a wide cream edge with the vine embroidered on it."""
    return shape(d, fill, sw) + f'<path d="{d}" fill="none" stroke="{pal["trim"]}" stroke-width="5" opacity="0.9"/>' \
        + f'<path d="{d}" fill="none" stroke="{pal["vine"]}" stroke-width="1.4" stroke-dasharray="3 5"/>'


def body(g, back=False):
    armR = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
    for L in (armR, mirror(armR)):
        g.append(shape(cr(L), SKIN, 1.5))
    legR = [(56, 400), (54, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 430)]
    for L in (legR, mirror(legR)):
        g.append(shape(poly(L), SKIN, 1.5))
    g.append(shape(cr(sym([(12, 176), (58, 198), (56, 250), (50, 290), (42, 326), (52, 370), (58, 402), (40, 430), (0, 436)])), SKIN, 1.5))
    if back:
        g.append('<path d="M0,214 L0,370" stroke="#d9b9a6" stroke-width="2"/>')        # the spine
        g.append('<path d="M-30,236 Q-18,246 -6,240 M30,236 Q18,246 6,240" stroke="#d9b9a6" stroke-width="1.6" fill="none"/>')
    else:
        g.append('<path d="M0,352 q2,5 0,9" stroke="#c9a89a" stroke-width="1.5" fill="none"/>')
    for s in (1, -1):
        g.append(f'<ellipse cx="{100 * s}" cy="460" rx="11" ry="15" fill="{SKIN}" stroke="{INK}" stroke-width="1.5"/>')


def boots(g, pal):
    bootR = [(39, 590), (43, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (9, 590)]
    for L in (bootR, mirror(bootR)):
        s = 1 if L[0][0] > 0 else -1
        g.append(shape(poly(L), pal["boot"], 1.8))
        g.append(trimmed(poly([(44 * s, 574)] + [(x * s, y) for x, y in hem(44, 574, 600, 3, 6)] + [(6 * s, 574)]), pal["cloth_d"], pal, 1.4))
        for y in (636, 666, 696):       # cross-laced front
            g.append(f'<path d="M{12 * s},{y} L{34 * s},{y + 14} M{34 * s},{y} L{12 * s},{y + 14}" stroke="{pal["trim"]}" stroke-width="1.6"/>')


def woman_u(cx, cy, pal, v=None, back=False):
    v = dict(BASE, **(v or {}))
    g = [f'<g transform="translate({cx},{cy})">']
    if v["cape"] == "veil":        # a long gauze cape behind the body, its edge cut in leaves
        g.append(shape(cr([(-60, 196), (60, 196), (96, 400), (104, 660)] + [(x, y) for x, y in hem(104, 640, 676, 6, -104)][:-1] + [(-104, 660), (-96, 400)], t=0.3), pal["gauze"], 1.4, extra='fill-opacity="0.75"'))
    if v["skirt"] == "two_layer":    # the long back layer: a tail of leaves to the calf
        g.append(shape(cr([(-56, 392), (56, 392), (74, 470), (68, 560)] + hem(68, 560, 640, 3)[:-1] + [(0, 640)] + [(-x, y) for x, y in reversed(hem(68, 560, 640, 3)[:-1])] + [(-68, 560), (-74, 470)], t=0.25), pal["cloth_d"], 1.8))
    body(g, back)
    boots(g, pal)
    # legs piece: shorts always, then the skirt
    g.append(shape(cr(sym([(54, 392), (58, 430), (40, 452), (6, 442), (0, 440)]), t=0.3), pal["shorts"], 1.6))
    sk = v["skirt"]
    if sk == "two_layer" and not back:      # the front: a mini of leaf panels
        g.append(trimmed(poly(sym([(56, 384), (64, 420)] + hem(66, 446, 468, 3)[:-1] + [(0, 468)])), pal["cloth"], pal))
    elif sk == "panels":         # a mini of loose panels, tassels at the tips
        for k, x in enumerate((-48, -24, 0, 24, 48)):
            g.append(trimmed(poly([(x - 14, 388), (x + 14, 388), (x + 12, 470 + (k % 2) * 10), (x, 482 + (k % 2) * 10), (x - 12, 470 + (k % 2) * 10)]), pal["cloth"] if k % 2 else pal["cloth_d"], pal, 1.4))
            if v["tassels"]:
                g.append(f'<path d="M{x},{482 + (k % 2) * 10} l0,14" stroke="{pal["trim"]}" stroke-width="2"/><ellipse cx="{x}" cy="{500 + (k % 2) * 10}" rx="3.5" ry="6" fill="{pal["trim"]}" stroke="{INK}" stroke-width="0.8"/>')
    elif sk == "strips":         # loose strips to the knee over the shorts, hips open high
        for x in (-44, -28, -12, 12, 28, 44):
            g.append(shape(poly([(x - 7, 390), (x + 7, 390), (x + 5, 560 - abs(x)), (x, 572 - abs(x)), (x - 5, 560 - abs(x))]), pal["gauze"], 1.2, extra='fill-opacity="0.85"'))
    # chest piece
    top = v["top"]
    if back and top == "halter":      # high collar, back open in a teardrop down to the waist
        g.append(trimmed(cr(sym([(10, 176), (58, 198), (56, 250), (50, 290), (42, 326), (52, 380), (0, 384)]), t=0.3), pal["cloth"], pal))
        g.append(trimmed("M0,196 C26,226 34,300 0,350 C-34,300 -26,226 0,196 Z", SKIN, pal, 1.4))
        g.append('<path d="M0,214 L0,346" stroke="#d9b9a6" stroke-width="2"/>')
    elif top == "halter":         # high collar in front, shoulders bare, a teardrop window over the cleavage
        g.append(trimmed(cr(sym([(10, 176), (22, 198), (52, 240), (56, 250), (50, 290), (42, 326), (52, 380), (0, 384)]), t=0.3), pal["cloth"], pal))
        g.append(trimmed("M0,224 C12,240 12,264 0,276 C-12,264 -12,240 0,224 Z", SKIN, pal, 1.2))
    elif top == "wrap":           # a crossed wrap top, a window at each side of the waist
        g.append(trimmed(cr(sym([(14, 176), (58, 198), (56, 250), (50, 290), (44, 330), (50, 384), (0, 390)]), t=0.3), pal["cloth"], pal))
        g.append(f'<path d="M-14,178 L36,330 M14,178 L-36,330" stroke="{pal["trim"]}" stroke-width="4"/>')
        for s in (1, -1):
            g.append(shape(cr([(40 * s, 318), (50 * s, 330), (48 * s, 362), (38 * s, 350)]), SKIN, 1.2))
    elif top == "off_crop":       # shoulders bare, cropped under the bust, a leaf gorget over the collarbones optional
        g.append(trimmed(cr(sym([(46, 232), (56, 250), (50, 290)] + hem(50, 300, 314, 2)[:-1] + [(0, 314)]), t=0.3), pal["cloth"], pal))
        g.append(f'<path d="{cr([(-56, 232), (-28, 244), (0, 250), (28, 244), (56, 232)], closed=False)}" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
    elif top == "laced":          # a short tunic laced at the sides, a diamond neckline
        g.append(trimmed(cr(sym([(14, 176), (58, 198), (56, 250), (50, 290), (42, 326), (54, 380)] + hem(58, 404, 424, 3)[:-1] + [(0, 424)]), t=0.3), pal["cloth"], pal))
        g.append(trimmed("M0,196 L18,236 L0,276 L-18,236 Z", SKIN, pal, 1.2))
        for s in (1, -1):
            for y in (300, 320, 340, 360):
                g.append(f'<path d="M{38 * s},{y} L{50 * s},{y + 12} M{50 * s},{y} L{38 * s},{y + 12}" stroke="{pal["trim"]}" stroke-width="1.6"/>')
    elif top == "knot_crop":      # a wrapped top knotted under the bust, the knot's ends hanging
        g.append(trimmed(cr(sym([(14, 176), (58, 198), (56, 250), (50, 290), (30, 306), (0, 300)]), t=0.3), pal["cloth"], pal))
        g.append(shape(cr([(-6, 296), (6, 296), (10, 340), (0, 332), (-10, 344)], t=0.2), pal["cloth_d"], 1.2))
    elif top == "body":           # a body-tunic cut high over the hips (shorts show at the hip openings)
        g.append(trimmed(cr(sym([(14, 176), (58, 198), (56, 250), (50, 290), (42, 326), (44, 372), (22, 440), (0, 444)]), t=0.3), pal["cloth"], pal))
    if not back and top not in ("off_crop",):
        g.append(f'<path d="M-44,262 Q-24,292 -4,270 M44,262 Q24,292 4,270" stroke="{pal["cloth_d"]}" stroke-width="2" fill="none"/>')
    if v["gorget"]:               # a collar of overlapping cloth leaves over the shoulders
        for k, a in enumerate((-60, -40, -20, 0, 20, 40, 60)):
            x = a * 0.95
            y = 190 + abs(a) * 0.55
            g.append(trimmed(f"M{x},{y - 14} C{x + 14},{y - 4} {x + 12},{y + 14} {x},{y + 22} C{x - 12},{y + 14} {x - 14},{y - 4} {x},{y - 14} Z", pal["cloth_d"], pal, 1.2))
    if v["tabard"] and not back:  # a long front strip over the mini
        g.append(trimmed(poly([(-22, 384), (22, 384), (24, 560), (0, 600), (-24, 560)]), pal["cloth_d"], pal))
        g.append(vine(0, 400, 0, 580, pal["vine"]))
    # sleeves: loose, from mid upper arm, tied with cord to the bracers
    if v["sleeves"] in ("tied", "gauze"):
        for s in (1, -1):
            sl = [(72 * s, 262), (86 * s, 262), (114 * s, 360), (104 * s, 380), (88 * s, 372), (70 * s, 290)]
            g.append(trimmed(cr(sl, t=0.3), pal["gauze"] if v["sleeves"] == "gauze" else pal["cloth_d"], pal, 1.4))
            g.append(f'<path d="M{100 * s},{376} L{98 * s},{390}" stroke="{pal["trim"]}" stroke-width="2"/>')
    # hands piece: bracers, the sleeves' cords tied round their top
    for s in (1, -1):
        g.append(shape(poly([(90 * s, 384), (106 * s, 380), (110 * s, 440), (94 * s, 444)]), LEATHER, 1.6))
        g.append(f'<path d="M{90 * s},{392} L{107 * s},{388}" stroke="{pal["trim"]}" stroke-width="2.4"/>')
        g.append(leaf_clasp(100 * s, 414, 7, pal["cloth"]))
    # belt, and the wide sash knotted at the left hip with two long tails
    g.append(shape(poly([(-58, 382), (58, 382), (60, 394), (-60, 394)]), LEATHER, 1.6))
    if v["sash"]:
        g.append(trimmed(poly([(-60, 370), (60, 370), (62, 390), (-62, 390)]), pal["sash"], pal, 1.4))
        sx = -54 if not back else 54
        g.append(shape(cr([(sx - 8, 376), (sx + 8, 376), (sx + 10, 392), (sx - 10, 392)], t=0.2), pal["sash"], 1.4))
        for dx, ln in ((-6, 150), (8, 120)):
            g.append(trimmed(poly([(sx + dx - 7, 390), (sx + dx + 7, 390), (sx + dx + 9, 390 + ln), (sx + dx, 398 + ln), (sx + dx - 9, 390 + ln)]), pal["sash"], pal, 1.2))
    g.append(leaf_clasp(0, 388, 8))
    if v["scarf"]:                # a long scarf at the throat, its ends down the back and one over the shoulder
        g.append(trimmed(cr([(-24, 170), (24, 170), (28, 190), (0, 200), (-28, 190)], t=0.3), pal["sash"], pal, 1.4))
        g.append(trimmed(poly([(18, 192), (32, 192), (40, 300), (26, 304)]), pal["sash"], pal, 1.2))
    # the cape: over the left shoulder only, with a long pointed hood fallen behind
    if v["cape"] == "one_shoulder":
        if back:
            g.append(trimmed(cr([(-10, 180), (-60, 196), (-84, 260), (-78, 360), (-40, 330), (-14, 240)], t=0.3), pal["cape"], pal))
            g.append(trimmed(cr([(-30, 186), (0, 182), (16, 196), (4, 260), (-6, 300), (-14, 250)], t=0.3), pal["cape_d"], pal, 1.4))
        else:
            g.append(trimmed(cr([(4, 178), (-58, 194), (-82, 258), (-76, 330), (-50, 300), (-30, 246), (-8, 216)], t=0.3), pal["cape"], pal))
            g.append(f'<path d="M4,180 L-46,252" stroke="{LEATHER_D}" stroke-width="5"/>')
            g.append(leaf_clasp(-8, 200, 8, pal["trim"]))
    if back:
        g.append(shape(cr([(-44, 110), (-40, 70), (0, 52), (40, 70), (44, 110), (46, 168), (30, 172), (-30, 172), (-46, 168)]), HAIR_F, 1.5))
        g.append(shape(poly([(-11, 160), (11, 160), (12, 192), (-12, 192)]), SKIN, 1.3))
        for s in (1, -1):
            g.append(shape(poly([(31 * s, 112), (52 * s, 92), (34 * s, 132)]), SKIN, 1.3))
    else:
        g.append(head("f", False))
        for s in (1, -1):
            g.append(shape(poly([(31 * s, 112), (52 * s, 92), (34 * s, 132)]), SKIN, 1.3))
        if v["scarf"] == "mask":   # pulled up over nose and mouth
            g.append(trimmed(cr([(-30, 136), (30, 136), (26, 166), (0, 174), (-26, 166)], t=0.3), pal["sash"], pal, 1.4))
    g.append("</g>")
    return "\n".join(g)


LEAF = dict(cloth="#4f7044", cloth_d="#36522f", cape="#5f7a48", cape_d="#425a32", trim="#e4dcb8", vine="#5e7d3c", gauze="#cfe0c2",
            sash="#8a6a3a", shorts="#2c3624", boot="#5a4030")
PALS = [
    LEAF,
    dict(LEAF, cloth="#2f5a52", cloth_d="#20403a", cape="#3e6658", cape_d="#2a4a40", sash="#5a3a5e", gauze="#cde3dc"),
    dict(LEAF, cloth="#5e7046", cloth_d="#435234", sash="#b0603a"),
    dict(LEAF, cloth="#8a4a2a", cloth_d="#6a361e", cape="#9a6a36", cape_d="#6e4a24", sash="#c98a2e", vine="#7a4a20", gauze="#ead8b8"),   # warm, human
    dict(LEAF, cloth="#e6ead8", cloth_d="#b8c4a0", cape="#cfe0c2", cape_d="#9fb490", sash="#6e8a50", vine="#6e8a50", gauze="#e4efd8"),   # pale elf
]
FIGS = [      # (title, two lines, palette, seed, back view)
    ("Poco común · semilla 0 (base)", ["Cuello alto sin hombros, lágrima en el escote, mangas", "atadas al brazal, falda de dos capas, fajín, capa a un hombro"], 0, {}, False),
    ("La misma base, de espalda", ["Espalda abierta en lágrima hasta la cintura,", "capa a medias, cola de hojas atrás"], 0, {}, True),
    ("Poco común · «Encapuchada»", ["Top cruzado con ventanas en la cintura, pañuelo", "como máscara, tabardo largo sobre la mini"], 1, dict(top="wrap", sleeves="none", skirt="panels", sash=False, scarf="mask", tabard=True), False),
    ("Poco común · «Mangas sueltas»", ["Sin hombros, corto bajo el busto, mangas de gasa", "atadas, mini de paneles, fajín con colas"], 2, dict(top="off_crop", sleeves="gauze", skirt="panels", cape=None), False),
    ("Poco común · «Cordones»", ["Túnica corta con lazado a los lados, escote en rombo,", "gola de hojas sobre los hombros, falda de dos capas"], 0, dict(top="laced", sleeves="none", gorget=True, cape=None, sash=False), False),
    ("Poco común · «Cazadora del claro»", ["Top anudado bajo el busto, paneles con borlas,", "bufanda larga, fajín (colores cálidos, aire humano)"], 3, dict(top="knot_crop", sleeves="none", skirt="panels", tassels=True, scarf=True, cape=None), False),
    ("Poco común · «Velo de gasa»", ["Capa larga de gasa con borde de hojas, body-túnica", "abierta en la cadera, falda de tiras sueltas"], 4, dict(top="body", sleeves="gauze", skirt="strips", cape="veil", sash=False), False),
]


def build(out_svg):
    Wc, Hc = 1760, 2010
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Arquera élfica Poco común: base y otras semillas</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">Sobre el Común: lino fino y gasa, ribete de contraste con enredadera bordada en todos los bordes, cordones y borlas de tela. '
         'Cuero solo donde ya está (brazales, cinto, botas). Sin ropa civil.</text>']
    for k, (title, lines, p, var, back) in enumerate(FIGS):
        row, col = divmod(k, 4)
        cx, top = 230 + col * 430, 100 + row * 950
        s.append(f'<text x="{cx}" y="{top + 28}" font-size="19" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append(woman_u(cx, top + 20, PALS[p], var, back))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top + 830 + j * 22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    # the man's Uncommon: the Common tunic with the trim, the sash and the one-shoulder cape
    cx, top = 230 + 3 * 430, 100 + 950
    s.append(f'<text x="{cx}" y="{top + 28}" font-size="19" font-weight="700" text-anchor="middle" fill="#2a2420">Arquero · Poco común (base)</text>')
    s.append(man(cx, top + 20, dict(PALS[0], cloth="#4f7044", cloth_d="#36522f"), dict(capelet=True)))
    for j, t in enumerate(["Túnica del Común con ribete bordado; después", "se le suma el fajín y la capa a un hombro"]):
        s.append(f'<text x="{cx}" y="{top + 830 + j * 22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc


if __name__ == "__main__":
    d = sys.argv[1]
    svg = os.path.abspath(os.path.join(d, "arquera_poco_comun.svg"))
    render(svg, *build(svg), svg.replace(".svg", ".png"))
