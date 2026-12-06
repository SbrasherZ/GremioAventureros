# Sketch sheet: the archer's HUMAN cloth seeds (not elven), Common and Uncommon, woman first then man
# (author 2026-12-06: «versión ropa humana en vez de élfica, al menos una por tier y con semillas diferentes»).
# Same pieces and materials as the elven sets; the elven marks go: straight hems instead of leaf points, plain stitched
# trim instead of the vine, round toggles instead of leaf clasps, no pointed ears; village dyes; cross-laced necks.
#   python herramientas/boceto_arquera_humana.py [folder]
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import boceto_arquera as ba  # noqa: E402
import boceto_arquera_poco as bp  # noqa: E402
from boceto_comun_mago_sanador import cr, poly, shape, render, INK, SKIN, LEATHER, LEATHER_D  # noqa: E402


def straight(x0, y0, y1, n, x1=0):
    """Same points as ba.hem but on one straight line at the elven tips' height."""
    return [(x0 + (x1 - x0) * k / (2 * n), y1) for k in range(1, 2 * n + 1)]


def toggle(x, y, s=9, col=LEATHER_D):
    """A round toggle button where the elven sets have a leaf clasp."""
    r = s * 0.62
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{col}" stroke="{INK}" stroke-width="1.3"/>' \
        f'<circle cx="{x}" cy="{y}" r="{r * 0.4}" fill="none" stroke="{INK}" stroke-width="0.7"/>'


def stitch(x0, y0, x1, y1, col):
    """A plain running stitch where the elven sets embroider a vine."""
    return f'<path d="M{x0},{y0} L{x1},{y1}" stroke="{col}" stroke-width="1.6" stroke-dasharray="5 4" fill="none"/>'


for mod in (ba, bp):           # the elven drawings, with the elven marks swapped out
    mod.hem, mod.leaf_clasp, mod.vine = straight, toggle, stitch
EARS = [shape(poly([(31 * s, 112), (52 * s, 92), (34 * s, 132)]), SKIN, 1.3) for s in (1, -1)] + \
    [shape(poly([(31 * s, 112), (50 * s, 94), (34 * s, 132)]), SKIN, 1.3) for s in (1, -1)]


def humanize(svg, extra=""):
    for e in EARS:
        svg = svg.replace(e + "\n", "").replace(e, "")
    i = svg.rfind("</g>")
    return svg[:i] + extra + svg[i:]


def lacing(y0, y1, w0, w1, n, col):
    """Cross-lacing over a V opening: rows from (y0, half-width w0) to (y1, w1)."""
    out = ""
    ys = [y0 + (y1 - y0) * k / n for k in range(n + 1)]
    ws = [w0 + (w1 - w0) * k / n for k in range(n + 1)]
    for k in range(n):
        out += f'<path d="M{-ws[k]},{ys[k]} L{ws[k + 1]},{ys[k + 1]} M{ws[k]},{ys[k]} L{-ws[k + 1]},{ys[k + 1]}" stroke="{col}" stroke-width="1.8"/>'
    for y, w in zip(ys, ws):
        out += f'<circle cx="{-w}" cy="{y}" r="2" fill="{LEATHER_D}"/><circle cx="{w}" cy="{y}" r="2" fill="{LEATHER_D}"/>'
    return out


def capelet(pal, man=False):
    """A short hood capelet with a straight hem, drawn over the elven one (whose hem is cut in leaf points)."""
    k = 1.18 if man else 1.0
    pts = [(16, 170), (60 * k, 194), (80 * k, 232), (72 * k, 258), (0, 260)]
    return shape(cr(pts + [(-x, y) for x, y in reversed(pts[:-1])], t=0.35), pal["cape"], 2) +         f'<path d="M{-70 * k},{250} L{70 * k},{252}" stroke="{pal["cape_d"]}" stroke-width="1.4" stroke-dasharray="5 4"/>' + toggle(0, 184, 9)


def sash(pal, xs=66, knot=-60):
    """A wide dyed sash on the belt, knotted at the left hip with two tails (the man's Uncommon)."""
    out = bp.trimmed(poly([(-xs, 370), (xs, 370), (xs + 2, 390), (-xs - 2, 390)]), pal["sash"], pal, 1.4)
    out += shape(cr([(knot - 8, 376), (knot + 8, 376), (knot + 10, 392), (knot - 10, 392)], t=0.2), pal["sash"], 1.4)
    for dx, ln in ((-6, 130), (8, 104)):
        out += bp.trimmed(poly([(knot + dx - 7, 390), (knot + dx + 7, 390), (knot + dx + 9, 390 + ln), (knot + dx - 9, 390 + ln)]), pal["sash"], pal, 1.2)
    return out


def cape_left(pal):
    """A short cape over the left shoulder, a toggle at the right collarbone (the man's Uncommon)."""
    out = bp.trimmed(cr([(6, 178), (-68, 196), (-98, 262), (-90, 344), (-60, 312), (-36, 248), (-8, 218)], t=0.3), pal["cape"], pal)
    out += f'<path d="M6,180 L-54,254" stroke="{LEATHER_D}" stroke-width="5"/>' + toggle(4, 196, 10)
    return out


# Village dyes (the 3D sheet uses the same four: crudo, glasto, rubia, ocre)
CRUDO = dict(cloth="#b5a07a", cloth_d="#7a5e40", cape="#8a6440", cape_d="#5e4430", trim="#5a4030", vine="#3e2c20",
             gauze="#e8e0cc", sash="#7a3a2a", shorts="#4a3a2c", boot="#5a4030")
GLASTO = dict(CRUDO, cloth="#3e5a8a", cloth_d="#2a3d60", cape="#7a7060", cape_d="#5a5244", trim="#d8cfb8", vine="#a89a80", sash="#a87a3a")
RUBIA = dict(CRUDO, cloth="#9a3a2c", cloth_d="#6e2a20", cape="#6e5a3c", cape_d="#4e3e2a", trim="#e0d4b8", vine="#b8a070", sash="#3e5a8a")
OCRE = dict(CRUDO, cloth="#b08a3a", cloth_d="#7a5e26", cape="#5e6a3c", cape_d="#424a2a", trim="#3e2c20", vine="#2a2018", sash="#9a3a2c")

FIGS = [      # (title, two lines, drawing)
    ("Común · semilla 100 (base humana)", ["Túnica recta con guarda oscura, botón al cuello,", "capucha con esclavina recta, paneles rectos"],
     lambda cx, cy: humanize(ba.woman(cx, cy, CRUDO, {}), capelet(CRUDO))),
    ("Común · semilla 170", ["Túnica en V con lazada cruzada, mangas", "cruzadas, mini de paneles rectos, sin capa"],
     lambda cx, cy: humanize(ba.woman(cx, cy, GLASTO, dict(neck="v", skirt="mini", capelet=False)), lacing(200, 262, 13, 4, 4, GLASTO["trim"]))),
    ("Poco común · «Montera» (base humana)", ["Túnica corta con lazado a los costados y escote", "en rombo, paneles con borlas, fajín, capa a un hombro"],
     lambda cx, cy: humanize(bp.woman_u(cx, cy, RUBIA, dict(top="laced", sleeves="none", skirt="panels", tassels=True, cape="one_shoulder")))),
    ("Poco común · «Cazadora del pueblo»", ["Top anudado bajo el busto, mangas atadas", "al brazal, paneles, bufanda larga"],
     lambda cx, cy: humanize(bp.woman_u(cx, cy, OCRE, dict(top="knot_crop", sleeves="tied", skirt="panels", sash=False, scarf=True, cape=None)))),
    ("Arquero · Común, semilla 100 (base humana)", ["Túnica recta a medio muslo, escarcelas rectas,", "capucha con esclavina, botón (pantalón: ranura civil)"],
     lambda cx, cy: humanize(ba.man(cx, cy, CRUDO, {}), capelet(CRUDO, True))),
    ("Arquero · Común, otra semilla", ["Sin mangas, cuello con lazada,", "sin capa"],
     lambda cx, cy: humanize(ba.man(cx, cy, GLASTO, dict(sleeves="none", capelet=False)), lacing(180, 214, 9, 3, 3, GLASTO["trim"]))),
    ("Arquero · Poco común (base humana)", ["Túnica recta con ribete cosido, fajín", "anudado, capa a un hombro con botón"],
     lambda cx, cy: humanize(ba.man(cx, cy, RUBIA, dict(capelet=False)), sash(RUBIA) + cape_left(RUBIA))),
    ("Arquero · Poco común, otra semilla", ["Sin mangas, fajín anudado,", "capucha con esclavina"],
     lambda cx, cy: humanize(ba.man(cx, cy, OCRE, dict(sleeves="none")), sash(OCRE) + capelet(OCRE, True))),
]


def build(out_svg):
    Wc, Hc = 1760, 2010
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Arquera y arquero con ropa humana (no élfica): Común y Poco común</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">Las mismas piezas y telas que las élficas; cambian las marcas: bordes rectos en vez de puntas de hoja, '
         'costura en vez de enredadera, botones en vez de hojas, lazadas; tintes de pueblo.</text>']
    for k, (title, lines, draw) in enumerate(FIGS):
        row, col = divmod(k, 4)
        cx, top = 230 + col * 430, 100 + row * 950
        s.append(f'<text x="{cx}" y="{top + 28}" font-size="18" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append(draw(cx, top + 20))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top + 830 + j * 22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc


if __name__ == "__main__":
    d = sys.argv[1] if len(sys.argv) > 1 else os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "docs", "galeria", "personajes", "bocetos")
    svg = os.path.abspath(os.path.join(d, "arquera_humana.svg"))
    render(svg, *build(svg), svg.replace(".svg", ".png"))
