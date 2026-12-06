# Sketch sheet: the woman's Common archer head piece, four seeds of one cloth/leather item (no metal helm):
# leaf headband, hunter's cap, raised hood, hunter's diadem. Reuses boceto_comun_mago_sanador.py's head and render.
#   python herramientas/boceto_arquera_cabeza.py docs/galeria/personajes/bocetos
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import cr, shape, head, render, INK, LEATHER, LEATHER_D  # noqa: E402
from boceto_arquera import leaf_clasp, LEAF_GREEN  # noqa: E402

GREEN, GREEN_D, WOOL, WOOL_D, CREAM, FEATHER = "#4f7a3a", "#36562a", "#6d8a45", "#4e6a30", "#efe3c2", "#d8cfb8"
TILE, SCALE = 300, 1.7


def feather(x, y, ang, ln=70, col=FEATHER):
    """A feather from its quill at (x, y), leaning ang degrees from vertical."""
    d = cr([(0, 0), (7, -ln * 0.35), (6, -ln * 0.8), (0, -ln), (-6, -ln * 0.8), (-7, -ln * 0.35)])
    return (f'<g transform="translate({x},{y}) rotate({ang})">' + shape(d, col, 1.2)
            + f'<path d="M0,4 L0,{-ln}" stroke="{INK}" stroke-width="1"/></g>')


def headband():
    """Seed 0: green linen band over the fringe, bronze leaf on the brow, two long tails tied at the back."""
    s = shape(cr([(-40, 104), (-52, 140), (-58, 186), (-50, 188), (-44, 142)]), GREEN, 1.4)
    s += shape(cr([(-38, 108), (-44, 146), (-42, 196), (-35, 196), (-36, 146)]), GREEN_D, 1.4)
    s += shape(cr([(-39, 98), (0, 84), (39, 98), (40, 108), (0, 95), (-40, 108)]), GREEN, 1.5)
    s += f'<path d="M-38,102 Q0,88 38,102" stroke="{CREAM}" stroke-width="1.2" fill="none" stroke-dasharray="3 3"/>'
    return s + leaf_clasp(0, 92, 10)


def cap():
    """Seed 1: hunter's felt cap, peak swept back, brim turned up in front, a long feather on the side."""
    s = feather(30, 74, 58, 92)
    s += shape(cr([(-42, 100), (-30, 62), (10, 48), (70, 40), (44, 66), (42, 100)]), GREEN, 1.6)
    s += shape(cr([(-46, 104), (-20, 86), (20, 84), (46, 100), (30, 112), (-30, 112)]), GREEN_D, 1.6)
    return s + f'<path d="M-40,100 Q0,80 44,98" stroke="{CREAM}" stroke-width="1.3" fill="none"/>'


def hood():
    """Seed 2: the wool hood raised over the head, a leaf-point cream edge round the face, clasped under the chin."""
    import math
    out = [(-60, 200), (-64, 120), (-44, 56), (0, 36), (44, 56), (64, 120), (60, 200), (0, 212)]
    pts = []
    for k in range(15):         # leaf points round the face opening, from the left jaw over the brow to the right jaw
        a = math.pi * (1.12 - 1.24 * k / 14)
        r = 46 if k % 2 else 40
        pts.append((r * math.cos(a), 128 - r * 1.35 * math.sin(a)))
    hole = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + " L20,186 L-20,186 Z"
    front = shape(cr(out) + " " + hole, WOOL, 1.6, extra='fill-rule="evenodd"')
    edge = "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts)
    front += f'<path d="{edge}" stroke="{CREAM}" stroke-width="2.4" fill="none" stroke-linejoin="round"/>'
    return shape(cr(out), WOOL_D, 1.6), front + leaf_clasp(0, 192, 9)


def diadem():
    """Seed 3: hunter's diadem: a braided leather circlet high on the head, a bronze leaf at the front,
    two short feathers and a string of wooden beads at the side."""
    s = feather(-30, 86, -40, 56) + feather(-36, 92, -62, 48, "#b9a888")
    s += shape(cr([(-40, 92), (0, 74), (40, 92), (40, 99), (0, 82), (-40, 99)]), LEATHER, 1.5)
    for k in range(9):
        x = -34 + k * 8.5
        y = 92 - 14 * (1 - (x / 40) ** 2)
        s += f'<path d="M{x - 3},{y + 4} L{x + 3},{y - 2}" stroke="{LEATHER_D}" stroke-width="1.4"/>'
    for k in range(5):
        s += f'<circle cx="{-42 - k * 1.5}" cy="{104 + k * 9}" r="3.6" fill="#a47a4a" stroke="{INK}" stroke-width="0.8"/>'
    return s + leaf_clasp(0, 76, 12, "#7f9a5a")


def build(out_svg):
    names = [("1 · vincha (base)", headband), ("2 · gorro de cazadora", cap), ("3 · capucha puesta", hood),
             ("4 · diadema de cazadora", diadem)]
    W, H = TILE * len(names), TILE + 110
    g = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{W}" height="{H}" font-family="Segoe UI, sans-serif">',
         f'<rect width="{W}" height="{H}" fill="#f3efe6"/>',
         '<text x="14" y="28" font-size="20" font-weight="700" fill="#2a2420">Arquera Común · cabeza (una prenda, 4 semillas; tela y cuero, sin metal salvo la hoja)</text>']
    for i, (label, fn) in enumerate(names):
        cx = i * TILE + TILE / 2
        g.append(f'<g transform="translate({cx},{60 - 30 * SCALE}) scale({SCALE})">')
        part = fn()
        if isinstance(part, tuple):   # the hood goes behind and around the head, its clasp in front
            g.append(part[0] + head("f", False) + part[1])
        else:
            g.append(head("f", False) + part)
        g.append('</g>')
        g.append(f'<text x="{cx}" y="{H - 18}" font-size="17" text-anchor="middle" fill="#2a2420">{label}</text>')
    g.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(g))
    return W, H


if __name__ == "__main__":
    d = sys.argv[1] if len(sys.argv) > 1 else "."
    svg = os.path.join(os.environ.get("TEMP", d), "arquera_cabeza.svg")
    render(svg, *build(svg), os.path.join(d, "arquera_cabeza.png"))
