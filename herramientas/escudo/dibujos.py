"""Draws the hundred crest figures of the game (own drawings) into svg/ and checks them.

  uv run -q --with resvg-py --with pillow --with numpy --with scipy --with shapely python dibujos.py [sheet.jpg Id Id ...]

Drawings live in lote*.py, helpers in trazo.py. With no ids it draws every figure and leaves the delivery sheets.
"""
import glob, importlib, io, itertools, math, os, sys, xml.dom.minidom
import numpy as np, resvg_py
from PIL import Image, ImageDraw
from scipy import ndimage as nd
HERE = os.path.dirname(os.path.abspath(__file__)); sys.path.insert(0, HERE)
SHEETS = os.path.join(HERE, '..', '..', 'docs', 'galeria', 'escudo', 'dibujos_propios')
import trazo
for f in sorted(glob.glob(HERE + '/lote*.py')): importlib.import_module(os.path.basename(f)[:-3])

# The order of the game's list: the forty-two there were, then the new ones by category.
ORDER = """Lion Griffin Wyvern DragonHead Wolf Bear Eagle Stag Raven Owl Unicorn Pegasus Rooster Serpent Castle Tower Crown Sword
CrossedSwords WingedSword CrossedAxes Hammer Bow Helmet Fist Chalice Key Oak FleurDeLis Rose Sun Moon Star PolarStar Flame Skull
Anvil Anchor Wheat Harp Book Wings
Bull Boar Cat Tiger Cobra Turtle Koi Spider Scorpion Bat
Phoenix Hydra Cerberus Kraken Minotaur Medusa Chimera Basilisk EasternDragon CoiledDragon NineTails Oni Mermaid Golem
SummonCircle Portal Slime CoreCrystal GuildTag Scroll Potion WizardHat Grimoire SwordInStone Mimic DemonCrown Fairy Gem
RuneFire RuneTide RuneGale RuneStone RuneStar RuneGate AllSeeingEye EndlessKnot Ouroboros TwinSpirits Elements RuneTree
Trident Scythe RoundShield Lantern Lotus Mountain Mushroom Laurel""".split()
assert len(ORDER) == 100 and set(ORDER) == set(trazo.FIGS), set(ORDER) ^ set(trazo.FIGS)
KEPT = {'Sword', 'Key'}   # drawn earlier and kept as they were: thin by design

def raster(s, n): return Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=s, width=n, height=n)))).convert('L')
def disk(r):
    y, x = np.mgrid[-r:r + 1, -r:r + 1]; return x * x + y * y <= r * r
def opened(m, r): return nd.distance_transform_edt(~(nd.distance_transform_edt(m) > r)) <= r if m.any() else m
def thin(m, scale):
    """Biggest area (256-px units) lost by opening the mask with a 9-unit disc (4.5 px): sharp tips lose little, thin strokes a lot."""
    r = 2.25 * scale - 1
    rest = m & ~opened(m, r); rest = nd.binary_opening(rest, iterations=1)
    lab, n = nd.label(rest)
    return 0 if n == 0 else max(nd.sum(rest, lab, range(1, n + 1))) / scale ** 2
def check(id, s):
    bad = []
    a = np.array(raster(s, 1024)) > 127; ys, xs = np.nonzero(a)
    lo, hi = min(xs.min(), ys.min()) / 2, (max(xs.max(), ys.max()) + 1) / 2
    side = max(xs.max() - xs.min(), ys.max() - ys.min()) / 1024
    if lo < 8 or hi > 504: bad.append(f'borde {lo:.0f}-{hi:.0f}')
    if not .80 <= side <= .88: bad.append(f'relleno {side:.2f}')
    ink = a.mean()
    if not (.175 <= ink <= .60 or id in KEPT): bad.append(f'tinta {ink:.2f}')
    t, h = thin(a, 4), thin(~a, 4)
    if t > 45: bad.append(f'trazo fino {t:.0f}')
    if h > 45: bad.append(f'hueco fino {h:.0f}')
    for what, m in (('mota', a), ('agujero', ~a)):
        lab, n = nd.label(m, np.ones((3, 3))); dt = nd.distance_transform_edt(m)
        for v in nd.maximum(dt, lab, range(1, n + 1)) if n else []:
            if 1.5 < v < 8.5:  # below that it is raster noise on a diagonal edge
                bad.append(f'{what} {v / 2:.1f}')
    return bad, ink
def build(ids):
    out = {}
    os.makedirs(HERE + '/svg', exist_ok=True)
    for id in ids:
        s = trazo.svg(trazo.draw(id))
        open(f'{HERE}/svg/{id}.svg', 'w', encoding='utf8').write(s); out[id] = s
    return out
def sheet(svgs, size, cols, label=True, pad=8, bg=(40, 43, 51)):
    rows = math.ceil(len(svgs) / cols); cw = size + pad; ch = size + pad + (14 if label else 0)
    im = Image.new('RGB', (cols * cw + pad, rows * ch + pad), bg); d = ImageDraw.Draw(im)
    for i, (n, s) in enumerate(svgs.items()):
        x, y = pad + i % cols * cw, pad + i // cols * ch
        big = raster(s, size * 4).resize((size, size), Image.BOX)
        im.paste(Image.new('RGB', (size, size), (255, 255, 255)), (x, y), big)
        if label: d.text((x + 2, y + size), n, fill=(255, 210, 90))
    return im
SHIELDS = [('NineTails', '#8f1d1d', '#f0b63a', '#f0b63a'), ('Kraken', '#123a5c', '#d8e4e8', '#7fa8b8'), ('Lion', '#97151c', '#e5b32f', '#e5b32f'),
           ('RuneTree', '#1d4a2c', '#e8dcae', '#c79a3a'), ('EasternDragon', '#e6dcbc', '#7a1420', '#7a1420'), ('SummonCircle', '#2b1a4a', '#c9a8f0', '#8a63c4'),
           ('Eagle', '#e2ae2d', '#1b1b1f', '#1b1b1f'), ('Slime', '#1f6b74', '#e9f6ef', '#e9f6ef'), ('Cerberus', '#1b1b1f', '#c8332e', '#c8332e'),
           ('Pegasus', '#2d5aa0', '#f2f2ee', '#f2f2ee'), ('Oni', '#ece6d6', '#23232a', '#b02a2a'), ('Rose', '#4a1538', '#f3c9d2', '#d9b45b')]
def shields(sv):
    im = Image.new('RGB', (4 * 420 + 20, 3 * 470 + 20), (40, 43, 51))
    for i, (id, field, ink, border) in enumerate(SHIELDS):
        body = sv[id].split('/>', 1)[1].replace('#fff', ink)
        s = (f'<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 400 450"><path d="M8 8H392V200C392 310 310 390 200 442C90 390 8 310 8 200Z" fill="{border}"/>'
             f'<path d="M22 22H378V200C378 300 302 374 200 426C98 374 22 300 22 200Z" fill="{field}"/><g transform="translate(58 42) scale(.555)">{body}</g></svg>'.replace('</svg></g></svg>', '</g></svg>'))
        im.paste(Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=s, width=400, height=450)))).convert('RGBA'), (i % 4 * 420 + 20, i // 4 * 470 + 20),
                 Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=s, width=400, height=450)))).convert('RGBA'))
    return im
def alike(sv):
    v = {}
    for n, s in sv.items():
        a = np.array(raster(s, 64), float).ravel(); a -= a.mean(); v[n] = a / np.linalg.norm(a)
    return sorted(((float(v[a] @ v[b]), a, b) for a, b in itertools.combinations(v, 2)), reverse=True)
if __name__ == '__main__':
    ids = sys.argv[2:] or ORDER
    sv = build(ids); fails = 0
    for id, s in sv.items():
        xml.dom.minidom.parseString(s)
        bad, ink = check(id, s)
        if bad: print(id, f'{ink:.2f}', bad); fails += 1
    if sys.argv[2:]:
        a = sheet(sv, 300, 5); b = sheet(sv, 40, 20, False)
        im = Image.new('RGB', (a.width, a.height + b.height), (40, 43, 51)); im.paste(a, (0, 0)); im.paste(b, (0, a.height)); im.save(sys.argv[1], quality=88)
    else:
        sheet(sv, 200, 10).save(SHEETS + '/figuras_100.jpg', quality=90)
        sheet(sv, 40, 20, False).save(SHEETS + '/figuras_40px.jpg', quality=95)
        shields(sv).save(SHEETS + '/escudos_12.jpg', quality=90)
        print('parecidas:', [(f'{c:.2f}', a, b) for c, a, b in alike(sv)[:4]])
        assert len(glob.glob(HERE + '/svg/*.svg')) == 100
    print(len(sv), 'figuras,', fails, 'con fallos')
