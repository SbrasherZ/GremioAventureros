# Sketch sheet: the elven archer's cloth armour, base (seed 0) and other seeds, woman first then man
# (SVG -> PNG via Edge headless, like boceto_comun_mago_sanador.py, whose drawing helpers it reuses).
#   python herramientas/boceto_arquera.py docs/galeria/personajes/bocetos
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import cr, sym, poly, mirror, shape, head, render, INK, SKIN, LEATHER, LEATHER_D  # noqa: E402

# Seed 0 of the woman's set; a seed changes these (one armour, many cuts). No civil clothes: no stockings, shirt or trousers
# on her; the man's grey trousers are his civil slot showing, drawn to show the armour stops at the tassets.
BASE = dict(top="tunic", neck="collar", sleeves="wraps", skirt="leaf", capelet=True)
LEAF_GREEN = "#7f9a5a"


def hem(x0, y0, y1, n, x1=0):
    """Right half of a leaf-point hem, from the outer edge (x0, y0) to the centre (x1): tips at y1, notches at y0."""
    pts = []
    for k in range(1, 2 * n + 1):
        x = x0 + (x1 - x0) * k / (2 * n)
        pts.append((x, y1 if k % 2 else y0 + (y1 - y0) * 0.35))
    return pts


def leaf_clasp(x, y, s=9, col=LEAF_GREEN):
    d = f"M{x},{y - s} C{x + s * 0.8},{y - s * 0.3} {x + s * 0.6},{y + s * 0.6} {x},{y + s} C{x - s * 0.6},{y + s * 0.6} {x - s * 0.8},{y - s * 0.3} {x},{y - s} Z"
    return shape(d, col, 1.3) + f'<path d="M{x},{y - s} L{x},{y + s}" stroke="{INK}" stroke-width="0.8"/>'


def vine(x0, y0, x1, y1, col):
    """An embroidered vine along an edge: a thin line with small leaves."""
    out = f'<path d="M{x0},{y0} L{x1},{y1}" stroke="{col}" stroke-width="1.6" fill="none"/>'
    for k in range(1, 5):
        t = k / 5
        x, y = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
        out += f'<ellipse cx="{x + 3}" cy="{y}" rx="3.4" ry="1.6" fill="{col}" transform="rotate(-35 {x + 3} {y})"/>'
    return out


def woman(cx, cy, pal, v=None):
    v = dict(BASE, **(v or {}))
    g = [f'<g transform="translate({cx},{cy})">']
    if v["capelet"]:      # the hood, fallen behind the shoulders
        g.append(shape(cr([(-50, 205), (-42, 176), (0, 184), (42, 176), (50, 205), (0, 224)]), pal["cape_d"], 1.5))
    # skin: arms, torso, legs (what the armour leaves bare shows)
    armR = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
    for L in (armR, mirror(armR)):
        g.append(shape(cr(L), SKIN, 1.5))
    if v["skirt"] == "slit":      # the long skirt's back panel, behind the legs: the slits show the thighs in front of it
        g.append(shape(cr([(-56, 386), (56, 386), (72, 470), (82, 560), (86, 652), (0, 664), (-86, 652), (-82, 560), (-72, 470)], t=0.3), pal["cloth_d"], 1.8))
    legR = [(56, 400), (54, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 430)]
    for L in (legR, mirror(legR)):
        g.append(shape(poly(L), SKIN, 1.5))
    g.append(shape(cr(sym([(12, 176), (58, 198), (56, 250), (50, 290), (42, 326), (52, 370), (58, 402), (40, 430), (0, 436)])), SKIN, 1.5))
    g.append('<path d="M0,352 q2,5 0,9" stroke="#c9a89a" stroke-width="1.5" fill="none"/>')       # navel
    for side in (1, -1):       # hands
        g.append(f'<ellipse cx="{100 * side}" cy="460" rx="11" ry="15" fill="{SKIN}" stroke="{INK}" stroke-width="1.5"/>')
    # feet: soft knee boots with a leaf-cut cuff
    bootR = [(39, 590), (43, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (9, 590)]
    for L in (bootR, mirror(bootR)):
        s = 1 if L[0][0] > 0 else -1
        g.append(shape(poly(L), pal["boot"], 1.8))
        cuff = [(44 * s, 578)] + [(x * s, y) for x, y in hem(44, 578, 600, 3, 6)] + [(6 * s, 578)]
        g.append(shape(poly(cuff), pal["cloth_d"], 1.4))
        g.append(f'<path d="M{9 * s},{640} L{41 * s},{652} M{9 * s},{676} L{37 * s},{688}" stroke="{LEATHER_D}" stroke-width="2"/>')
    # legs piece: close shorts under every cut, then the skirt of the seed
    g.append(shape(cr(sym([(54, 392), (58, 430), (40, 452), (6, 442), (0, 440)]), t=0.3), pal["shorts"], 1.6))
    sk = v["skirt"]
    if sk == "leaf":       # overlapping leaf panels to mid-thigh
        g.append(shape(poly(sym([(56, 384), (66, 430)] + hem(72, 470, 500, 4)[:-1] + [(0, 500)])), pal["cloth"], 1.8))
    elif sk == "mini":
        g.append(shape(poly(sym([(56, 384), (64, 420)] + hem(68, 446, 466, 3)[:-1] + [(0, 466)])), pal["cloth"], 1.8))
    elif sk == "loincloth":       # long front and back panels, hips bare at the sides
        g.append(shape(poly([(-26, 392), (26, 392), (30, 560), (0, 610), (-30, 560)]), pal["cloth"], 1.8))
        g.append(vine(0, 400, 0, 590, pal["trim"]))
        for s in (1, -1):
            g.append(shape(poly([(46 * s, 392), (60 * s, 396), (64 * s, 470), (50 * s, 500), (44 * s, 470)]), pal["cloth_d"], 1.4))
    elif sk == "slit":       # long to the calf, open high on both thighs
        g.append(shape(poly([(-30, 386), (30, 386), (34, 560), (0, 652), (-34, 560)]), pal["cloth"], 1.8))
        g.append(vine(0, 400, 0, 630, pal["trim"]))
    # sleeves (they belong to the chest piece)
    if v["sleeves"] in ("wraps", "detached"):
        top = 198 if v["sleeves"] == "wraps" else 262
        slR = [(56, top), (66, top + 6), (100, 330), (108, 436), (92, 438), (82, 335), (60, top + 50)] if v["sleeves"] == "wraps" \
            else [(72, 262), (84, 262), (100, 330), (108, 436), (92, 438), (82, 335), (70, 290)]
        for L in (slR, mirror(slR)):
            s = 1 if L[0][0] > 0 else -1
            g.append(shape(cr(L), pal["cloth_d"], 1.6))
            for y in (300, 340, 380):      # the cross-wrap
                g.append(f'<path d="M{(70 + (y - 300) * 0.25) * s},{y} L{(96 + (y - 300) * 0.1) * s},{y + 22}" stroke="{pal["trim"]}" stroke-width="1.6"/>')
            if v["sleeves"] == "detached":
                g.append(shape(poly([(70 * s, 258), (86 * s, 258), (88 * s, 270), (70 * s, 272)]), pal["trim"], 1.2))
    # chest piece: a fitted tunic, or cropped under the bust; four necklines
    neck = v["neck"]
    if v["top"] == "tunic":
        low = [(54, 380), (60, 404)] + hem(60, 404, 428, 3)[:-1] + [(0, 428)]
    else:
        low = [(50, 292)] + hem(50, 300, 314, 2)[:-1] + [(0, 314)]
    side = [(56, 248), (52, 286)] + ([(42, 326)] if v["top"] == "tunic" else [])
    if neck == "one_shoulder":       # right shoulder covered, left shoulder and collarbone bare
        R = [(14, 176), (58, 198)] + side + low
        L = [(-x, y) for x, y in reversed(side + low[:-1])]
        g.append(shape(cr(R + L + [(-40, 236)], t=0.3), pal["cloth"], 2))
        g.append(f'<path d="M-40,236 L14,176" stroke="{pal["trim"]}" stroke-width="4"/>')
    elif neck == "halter":       # a strap round the neck, shoulders and upper back bare
        top = [(8, 178), (20, 200), (50, 236)]
        g.append(shape(cr(sym(top + side + low), t=0.3), pal["cloth"], 2))
        g.append(f'<path d="M-20,200 L0,232 L20,200" stroke="{pal["trim"]}" stroke-width="3" fill="none"/>')
        g.append(shape("M-12,206 L12,206 L0,232 Z", SKIN, 1.2))
    else:
        g.append(shape(cr(sym([(14, 176), (58, 198)] + side + low), t=0.3), pal["cloth"], 2))
    if neck == "collar":
        g.append(f'<path d="M-14,176 Q0,192 14,176" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
    elif neck == "v":
        g.append(shape("M-16,177 L16,177 L0,282 Z", SKIN, 1.5))
        g.append(f'<path d="M-16,177 L0,282 L16,177" stroke="{pal["trim"]}" stroke-width="4" fill="none"/>')
    g.append('<path d="M-44,262 Q-24,292 -4,270 M44,262 Q24,292 4,270" stroke="' + pal["cloth_d"] + '" stroke-width="2" fill="none"/>')
    if v["top"] == "tunic":
        g.append(vine(-52, 410, 52, 410, pal["trim"]))
    # hands piece: archer's bracers on both forearms (leather, a leaf tooled on them)
    for s in (1, -1):
        g.append(shape(poly([(90 * s, 372), (106 * s, 368), (110 * s, 434), (94 * s, 438)]), LEATHER, 1.6))
        g.append(leaf_clasp(100 * s, 402, 8, pal["cloth"]))
    # belt low on the hips, leaf buckle, a small pouch
    g.append(shape(poly([(-58, 382), (58, 382), (60, 396), (-60, 396)]), LEATHER, 1.6))
    g.append(leaf_clasp(0, 389, 9))
    g.append(shape(cr([(50, 398), (74, 398), (76, 426), (62, 432), (50, 424)]), LEATHER_D, 1.4))
    if v["capelet"]:      # short leaf capelet over the shoulders, its hood fallen behind
        capR = [(16, 170), (60, 194), (78, 230)] + [(66, 244), (52, 236), (40, 254), (24, 242), (0, 254)]
        g.append(shape(cr(sym(capR), t=0.35), pal["cape"], 2))
        g.append(leaf_clasp(0, 184, 9, pal["trim"]))
    g.append(head("f", False))
    # the elf's ears
    for s in (1, -1):
        g.append(shape(poly([(31 * s, 112), (52 * s, 92), (34 * s, 132)]), SKIN, 1.3))
    g.append("</g>")
    return "\n".join(g)


def man(cx, cy, pal, v=None):
    v = dict(dict(sleeves="wraps", capelet=True), **(v or {}))
    W = 1.18
    g = [f'<g transform="translate({cx},{cy})">']
    if v["capelet"]:
        g.append(shape(cr([(-58, 205), (-48, 176), (0, 184), (48, 176), (58, 205), (0, 224)]), pal["cape_d"], 1.5))
    # civil trousers (his own slot), boots
    g.append(shape(poly([(54, 420), (46, 610), (10, 610), (2, 430), (-2, 430), (-10, 610), (-46, 610), (-54, 420)]), "#6b6f78", 1.5))
    bootR = [(46, 590), (48, 650), (34, 742), (48, 772), (6, 774), (8, 742), (10, 650), (10, 590)]
    for L in (bootR, mirror(bootR)):
        s = 1 if L[0][0] > 0 else -1
        g.append(shape(poly(L), pal["boot"], 1.8))
        g.append(shape(poly([(50 * s, 578)] + [(x * s, y) for x, y in hem(50, 578, 600, 3, 6)] + [(6 * s, 578)]), pal["cloth_d"], 1.4))
    armR = [(70, 200), (82, 206), (112, 330), (114, 432), (96, 434), (90, 335), (66, 262)]
    for s in (1, -1):
        g.append(f'<ellipse cx="{104 * s}" cy="452" rx="12" ry="16" fill="{SKIN}" stroke="{INK}" stroke-width="1.5"/>')
        if v["sleeves"] == "wraps":
            g.append(shape(cr([(x * s, y) for x, y in armR]), pal["cloth_d"], 1.6))
        else:
            g.append(shape(cr([(x * s, y) for x, y in armR]), SKIN, 1.5))
    # tunic to mid-thigh with a leaf hem; tassets of leaf panels are the legs piece
    g.append(shape(cr(sym([(16, 176), (72, 200), (64, 255), (62, 330), (60, 400)] + hem(64, 470, 496, 4)[:-1] + [(0, 496)]), t=0.3), pal["cloth"], 2))
    g.append(f'<path d="M-16,176 L0,200 L16,176" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
    g.append(vine(0, 210, 0, 380, pal["trim"]))
    for s in (1, -1):
        g.append(shape(poly([(36 * s, 404), (70 * s, 404), (78 * s, 470), (56 * s, 492), (40 * s, 470)]), pal["cloth_d"], 1.6))
        g.append(shape(poly([(96 * s, 362), (114 * s, 358), (116 * s, 426), (98 * s, 430)]), LEATHER, 1.6))
        g.append(leaf_clasp(106 * s, 394, 8, pal["cloth"]))
    g.append(shape(poly([(-64, 384), (64, 384), (66, 400), (-66, 400)]), LEATHER, 1.6))
    g.append(leaf_clasp(0, 392, 9))
    g.append(f'<path d="M70,204 L-60,382" stroke="{LEATHER_D}" stroke-width="9"/>')      # the quiver's strap (the quiver is the weapon's)
    if v["capelet"]:
        capR = [(16, 170), (72, 196), (92, 232)] + [(78, 246), (60, 238), (46, 256), (26, 244), (0, 256)]
        g.append(shape(cr(sym(capR), t=0.35), pal["cape"], 2))
        g.append(leaf_clasp(0, 184, 9, pal["trim"]))
    g.append(head("m", False))
    for s in (1, -1):
        g.append(shape(poly([(31 * s, 112), (50 * s, 94), (34 * s, 132)]), SKIN, 1.3))
    g.append("</g>")
    return "\n".join(g)


FOREST = dict(cloth="#4e6b3f", cloth_d="#36502c", cape="#6a7a45", cape_d="#4c5a30", trim="#d8cfa8", shorts="#2c3624", boot="#5a4030")
PALS = [
    FOREST,
    dict(FOREST, cloth="#5b6f4a", cloth_d="#3e5032", trim="#c9b98a"),
    dict(FOREST, cloth="#2f5a52", cloth_d="#20403a", cape="#4a6a5c", cape_d="#33493f", trim="#d6d0b4"),
    dict(FOREST, cloth="#7a4a2c", cloth_d="#5a3420", cape="#8a6a3a", cape_d="#5e4826", trim="#e0c98e"),     # autumn
]
FIGS = [      # (who, title, two lines, palette, seed)
    ("f", "Arquera · semilla 0 (base)", ["Túnica ceñida, cuello alto, mangas", "cruzadas, falda de hojas, capa"], 0, {}),
    ("f", "Arquera · otra semilla", ["Top corto en V, sin mangas,", "mini de hojas, sin capa"], 1, dict(top="crop", neck="v", sleeves="none", skirt="mini", capelet=False)),
    ("f", "Arquera · otra semilla", ["Un hombro al aire, mangas sueltas,", "paños largos adelante y atrás"], 2, dict(neck="one_shoulder", sleeves="detached", skirt="loincloth", capelet=False)),
    ("f", "Arquera · otra semilla", ["Top corto al cuello (espalda al aire),", "falda larga con tajos altos"], 3, dict(top="crop", neck="halter", sleeves="none", skirt="slit", capelet=False)),
    ("f", "Arquera · otra semilla", ["Túnica en V, mangas cruzadas,", "mini de hojas"], 3, dict(neck="v", skirt="mini", capelet=False)),
    ("f", "Arquera · otra semilla", ["Top corto al cuello, mangas sueltas,", "paños largos, capa"], 0, dict(top="crop", neck="collar", sleeves="detached", skirt="loincloth")),
    ("m", "Arquero · semilla 0 (base)", ["Túnica a medio muslo, escarcelas de", "hojas, capa (pantalón: ranura civil)"], 0, {}),
    ("m", "Arquero · otra semilla", ["Sin mangas, brazales,", "sin capa"], 3, dict(sleeves="none", capelet=False)),
]


def build(out_svg):
    Wc, Hc = 1760, 2010
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Arquera y arquero, tela élfica: base y otras semillas</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">Una sola armadura en cuatro piezas (pecho, brazales, piernas, botas); la semilla cambia corte, escote, mangas, largo y capa. '
         'Lino y lana verdes, cuero, hojas bordadas. Sin ropa civil.</text>']
    for k, (who, title, lines, p, var) in enumerate(FIGS):
        row, col = divmod(k, 4)
        cx, top = 230 + col * 430, 100 + row * 950
        s.append(f'<text x="{cx}" y="{top + 28}" font-size="19" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append((woman if who == "f" else man)(cx, top + 20, PALS[p], var))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top + 830 + j * 22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc


if __name__ == "__main__":
    d = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "galeria", "personajes", "bocetos")
    svg = os.path.abspath(os.path.join(d, "arquera_semillas.svg"))
    render(svg, *build(svg), svg.replace(".svg", ".png"))
