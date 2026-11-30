"""Builds the crest figures' distance-field atlas (Juego/Assets/Resources/Escudo/figuras.bytes, a PNG) from svg/.

  uv run --with resvg-py --with pillow --with numpy --with scipy python herramientas/escudo/figuras.py [output]

Every silhouette is our own (dibujos.py draws them). The names and their order are CrestFigure's in Core/Crest.cs.
"""
import io, os, re, sys
import numpy as np
import resvg_py
from PIL import Image
from scipy.ndimage import distance_transform_edt

HERE = os.path.dirname(os.path.abspath(__file__))
JUEGO = os.path.join(HERE, '..', '..', 'Juego', 'Assets')
CELL, BIG, COLS, SPREAD = 256, 2048, 10, 24  # SPREAD: cell pixels the distance covers on each side
FILL = 0.86                                  # part of the cell the figure's longer side takes

def names():
    source = open(f'{JUEGO}/Scripts/Core/Crest.cs', encoding='utf8').read()
    body = re.search(r'enum CrestFigure\s*\{(.*?)\}', source, re.S).group(1)
    return re.findall(r'\w+', re.sub(r'//.*', '', body))

def mask(name):
    s = open(f'{HERE}/svg/{name}.svg', encoding='utf8').read()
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

def main(output):
    figures = names()
    drawn = {f[:-4] for f in os.listdir(f'{HERE}/svg')}
    assert set(figures) == drawn and len(figures) == len(drawn), set(figures) ^ drawn
    rows = (len(figures) + COLS - 1) // COLS
    atlas = np.zeros((rows * CELL, COLS * CELL), np.uint8)
    for i, name in enumerate(figures):
        r, c = divmod(i, COLS)
        atlas[r * CELL:(r + 1) * CELL, c * CELL:(c + 1) * CELL] = cell(mask(name))
    Image.fromarray(atlas).save(output, format='PNG', optimize=True)
    print(len(figures), atlas.shape)

main(sys.argv[1] if len(sys.argv) > 1 else f'{JUEGO}/Resources/Escudo/figuras.bytes')
