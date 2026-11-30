"""Builds the crest figures' distance-field atlas (Juego/Assets/Resources/Escudo/figuras.bytes, a PNG) from SVG silhouettes.

  uv run --with resvg-py --with pillow --with numpy --with scipy python herramientas/escudo/figuras.py herramientas/escudo/svg Juego/Assets/Resources/Escudo/figuras.bytes

Most silhouettes come from game-icons.net (CC BY 3.0; authors in Assets/Terceros/LEEME.md); the rest are drawn here.
The order is CrestFigure's in Core/Crest.cs.
"""
import io, math, re, sys
import numpy as np
import resvg_py
from PIL import Image
from scipy.ndimage import distance_transform_edt

CELL, BIG, COLS, SPREAD = 256, 2048, 7, 24  # SPREAD: cell pixels the distance covers on each side
FILL = 0.86                                  # part of the cell the figure's longer side takes

def svg(body):
    return f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512">{body}</svg>'

SWORD = svg('''<g fill="#fff"><path d="M256 6 L306 84 L298 326 H214 L206 84Z"/>
<path d="M112 300 q-10 34 16 48 q12 6 34 4 H350 q22 2 34 -4 q26 -14 16 -48 q-10 24 -34 26 H146 q-24 -2 -34 -26Z"/>
<path d="M226 364 H286 L278 436 H234Z"/><circle cx="256" cy="468" r="38"/></g>
<path fill="#000" d="M250 84 L256 72 L262 84 V300 H250Z M226 380 h60 v9 h-60z M226 404 h60 v9 h-60z"/><circle cx="256" cy="468" r="14" fill="#000"/>''')
def star(n, R, r, rot=-90):
    p = []
    for i in range(2 * n):
        a = math.radians(rot + i * 180 / n); q = R if i % 2 == 0 else r
        p.append(f'{256 + q * math.cos(a):.2f},{256 + q * math.sin(a):.2f}')
    return ' '.join(p)
# Five-pointed star with faceted halves cut by a groove from the centre to every tip.
STAR = svg(f'<polygon fill="#fff" points="{star(5, 248, 98)}"/>' + ''.join(
    f'<path stroke="#000" stroke-width="7" d="M256 256 L{256 + 232 * math.cos(math.radians(-90 + 72 * i)):.1f} {256 + 232 * math.sin(math.radians(-90 + 72 * i)):.1f}"/>' for i in range(5)))
KEY = svg('''<g fill="#fff"><circle cx="256" cy="66" r="58"/><circle cx="190" cy="132" r="58"/><circle cx="322" cy="132" r="58"/>
<rect x="206" y="176" width="100" height="30" rx="10"/><rect x="232" y="190" width="48" height="314" rx="12"/><rect x="214" y="222" width="84" height="22" rx="8"/>
<path d="M276 352 H372 V392 H344 V412 H372 V482 H326 V452 H304 V482 H276Z"/></g>
<g fill="#000"><circle cx="256" cy="66" r="27"/><circle cx="190" cy="132" r="27"/><circle cx="322" cy="132" r="27"/></g>''')
MOON = svg('<path fill="#fff" d="M342 40 A224 224 0 1 0 462 330 A176 176 0 1 1 342 40Z"/>')

# (file or drawing, degrees turned clockwise)
FIGURES = [
    ('lorc_lion', 0), ('delapouite_griffin-symbol', 0), ('lorc_wyvern', 0), ('delapouite_spiked-dragon-head', 0),
    ('lorc_wolf-head', 0), ('delapouite_bear-head', 0), ('lorc_eagle-emblem', 0), ('caro-asercion_deer', 0),
    ('lorc_raven', 0), ('lorc_owl', 0), ('delapouite_unicorn', 0), ('skoll_pegasus', 0), ('delapouite_rooster', 0),
    ('lorc_sea-dragon', 0), ('delapouite_castle', 0), ('lorc_stone-tower', 0), ('lorc_queen-crown', 0), (SWORD, 0),
    ('lorc_crossed-swords', 0), ('lorc_winged-sword', 0), ('lorc_crossed-axes', 0), ('delapouite_thor-hammer', -45),
    ('lorc_pocket-bow', 0), ('lorc_crested-helmet', 0), ('lorc_mailed-fist', 0), ('lorc_jeweled-chalice', 0),
    (KEY, 0), ('lorc_oak', 0), ('delapouite_fleur-de-lys', 0), ('lorc_rose', 0),
    ('caro-asercion_heraldic-sun', 0), (MOON, 0), (STAR, 0), ('delapouite_polar-star', 0), ('lorc_small-fire', 0),
    ('lorc_skull-crossed-bones', 0), ('lorc_anvil', 0), ('lorc_anchor', 45), ('lorc_wheat', 0), ('delapouite_harp', 0),
    ('lorc_open-book', 0), ('lorc_steelwing-emblem', 0),
]

def mask(name, turn, folder):
    text = name if name.startswith('<svg') else open(f'{folder}/{name}.svg', encoding='utf8').read()
    text = re.sub(r'<path d="M0 0h512v512H0z"/>', '', text)
    if 'fill="#fff"' not in text: text = text.replace('<path ', '<path fill="#fff" ')
    # black parts of the drawings here are cuts: over a black ground, white is ink
    text = text.replace('<svg ', '<svg ', 1)
    inner = text[text.index('>') + 1: text.rindex('</svg>')]
    s = f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="-160 -160 832 832"><rect x="-160" y="-160" width="832" height="832"/><g transform="rotate({turn} 256 256)">{inner}</g></svg>'
    png = resvg_py.svg_to_bytes(svg_string=s, width=BIG, height=BIG)
    return np.array(Image.open(io.BytesIO(bytes(png))).convert('L')) > 127

def cell(m):
    ys, xs = np.nonzero(m)
    x0, x1, y0, y1 = xs.min(), xs.max() + 1, ys.min(), ys.max() + 1
    side = int(round(max(x1 - x0, y1 - y0) / FILL))
    out = np.zeros((side, side), bool)
    oy, ox = (side - (y1 - y0)) // 2, (side - (x1 - x0)) // 2
    out[oy:oy + y1 - y0, ox:ox + x1 - x0] = m[y0:y1, x0:x1]
    d = distance_transform_edt(out) - distance_transform_edt(~out)
    d = np.where(d > 0, d - 0.5, d + 0.5) * CELL / side
    im = Image.fromarray(d.astype(np.float32)).resize((CELL, CELL), Image.BOX)
    return np.clip(np.round(127.5 + np.array(im) / SPREAD * 127.5), 0, 255).astype(np.uint8)

def main(folder, output):
    rows = (len(FIGURES) + COLS - 1) // COLS
    atlas = np.zeros((rows * CELL, COLS * CELL), np.uint8)
    for i, (name, turn) in enumerate(FIGURES):
        r, c = divmod(i, COLS)
        atlas[r * CELL:(r + 1) * CELL, c * CELL:(c + 1) * CELL] = cell(mask(name, turn, folder))
    Image.fromarray(atlas).save(output, format='PNG', optimize=True)
    print(len(FIGURES), atlas.shape)

main(sys.argv[1], sys.argv[2])
