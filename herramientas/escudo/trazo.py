"""Drawing helpers for the crest figures: every figure is shapely geometry on a 512 canvas (ink = white)."""
import math
import numpy as np
from scipy.interpolate import CubicSpline, PchipInterpolator
from shapely.geometry import Polygon, Point, LineString, box
from shapely.ops import unary_union
from shapely import affinity as af

GAP = 12          # black line around a layer laid over another, in units of the finished figure
FILL = 432        # longer side of the finished figure (84 % of 512)
MIN = 9.4         # nothing thinner than this survives, in ink or in gaps
S = {'gap': GAP}  # GAP in the scale the figure is drawn at
FIGS = {}         # id -> (Spanish name, category, builder)

def fig(id, name, cat, sym=False):
    def deco(fn): FIGS[id] = (name, cat, fn, sym); return fn
    return deco

# ---- points ----
def pts(s):
    """'x,y x,y! x,y,w' -> [(x, y, w, corner)]"""
    if not isinstance(s, str): return [(p[0], p[1], p[2] if len(p) > 2 else 0, False) for p in s]
    out = []
    for t in s.split():
        c = t.endswith('!'); v = [float(q) for q in t.rstrip('!').split(',')]
        out.append((v[0], v[1], v[2] if len(v) > 2 else 0, c))
    return out

def _cr(p, n=14):
    """Open cubic spline through the points (centripetal, any dimension), n steps per span, without its last point."""
    p = np.array(p, float)
    if len(p) > 2: p = p[np.r_[True, np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1) > 1e-6]]
    if len(p) == 2: return [tuple(p[0] + (p[1] - p[0]) * i / n) for i in range(n)]
    t = np.r_[0, np.cumsum(np.linalg.norm(np.diff(p[:, :2], axis=0), axis=1) ** .6)]
    q = CubicSpline(t, p, bc_type='natural')(np.concatenate([np.linspace(a, b, n, endpoint=False) for a, b in zip(t, t[1:])]))
    if p.shape[1] > 2: q[:, 2] = PchipInterpolator(range(len(p)), p[:, 2])(np.linspace(0, len(p) - 1, len(q), endpoint=False))   # widths never overshoot
    return [tuple(v) for v in q]

def ok(g): return g.buffer(0)
def C(s):
    """Closed shape: smooth through the points, sharp at the ones marked '!'."""
    p = [(a, b, c) for a, b, _, c in pts(s)]; n = len(p)
    cs = [i for i in range(n) if p[i][2]]
    if not cs:
        q = [x[:2] for x in p]; q = q[-3:] + q + q[:4]; full = _cr(q)
        return ok(Polygon(full[14 * 3:14 * (3 + n)]))
    out = []
    for k, i in enumerate(cs):
        j = cs[(k + 1) % len(cs)]
        run = [p[(i + m) % n][:2] for m in range(((j - i - 1) % n) + 2)]
        out += _cr(run)
    return ok(Polygon(out))
def G(s):
    """Straight polygon."""
    return ok(Polygon([(a, b) for a, b, *_ in pts(s)]))
def T(s, w=None):
    """Brush stroke through 'x,y,width' points; a width of 0 is a point. w fixes the width of all of them."""
    src = pts(s)
    q = [(a, b, w if w is not None else c) for a, b, c, _ in src]
    last = q[-1]
    q = [(a, b, max(0, c)) for a, b, c in _cr(q, 18)] + [last]
    parts = []
    for (x0, y0, w0), (x1, y1, w1) in zip(q, q[1:]):
        a = Point(x0, y0).buffer(max(w0 / 2, .05), 12); b = Point(x1, y1).buffer(max(w1 / 2, .05), 12)
        parts.append(unary_union([a, b]).convex_hull)
    return unary_union(parts)
def L(s, w=GAP):
    """Straight line strip with flat ends."""
    return LineString([(a, b) for a, b, *_ in pts(s)]).buffer(w / 2, join_style='mitre', cap_style='flat')
def O(x, y, r): return Point(x, y).buffer(r, 48)
def E(x, y, rx, ry, a=0): return af.rotate(af.scale(Point(x, y).buffer(1, 48), rx, ry), a, origin=(x, y))
def R(x, y, w, h, r=0):
    b = box(x + r, y + r, x + w - r, y + h - r)
    return b.buffer(r, 16) if r else b
def ring(x, y, R_, r): return O(x, y, R_).difference(O(x, y, r))
def star(x, y, n, R_, r, rot=-90):
    return Polygon([(x + (R_ if i % 2 == 0 else r) * math.cos(math.radians(rot + i * 180 / n)),
                     y + (R_ if i % 2 == 0 else r) * math.sin(math.radians(rot + i * 180 / n))) for i in range(2 * n)])
def ngon(x, y, n, r, rot=-90):
    return Polygon([(x + r * math.cos(math.radians(rot + i * 360 / n)), y + r * math.sin(math.radians(rot + i * 360 / n))) for i in range(n)])
def U(*g): return unary_union([x for x in g])
def mir(g, x=256): return af.scale(g, -1, 1, origin=(x, 0))
def both(g): return U(g, mir(g))
def rot(g, a, x=256, y=256): return af.rotate(g, a, origin=(x, y))
def mv(g, x, y): return af.translate(g, x, y)
def sc(g, k, x=256, y=256, ky=None): return af.scale(g, k, k if ky is None else ky, origin=(x, y))
def fan(g, n, x=256, y=256, off=0): return U(*[rot(g, off + 360 / n * i, x, y) for i in range(n)])

# ---- motifs ----
def feather(x, y, a, Ln, q):
    """Feather hanging from (x, y); a = 0 points down, positive turns clockwise."""
    g = C(f'{-q},-8! {-q*1.2},{Ln*.5} {-q*.75},{Ln*.86} 0,{Ln}! {q*.75},{Ln*.86} {q*1.2},{Ln*.5} {q},-8!')
    return mv(rot(g, a, 0, 0), x, y)
def petal(x, y, a, Ln, q):
    """Pointed oval from (x, y); a = 0 points up, clockwise."""
    g = C(f'0,0! {-q},{-Ln*.45} 0,{-Ln}! {q},{-Ln*.45}')
    return mv(rot(g, a, 0, 0), x, y)
def lock(x, y, a, Ln, q, bend=0):
    """Tapering curved lock of hair; a = 0 points up; bend moves the tip sideways (right positive)."""
    g = T([(0, 0, q * 2), (bend * .08, -Ln * .4, q * 1.9), (bend * .45, -Ln * .75, q * 1.1), (bend, -Ln, 0)])
    return mv(rot(g, a, 0, 0), x, y)
def spiral(x, y, r0, r1, turns, start, w0, w1, n=40, dirn=1):
    return [(x + (r0 + (r1 - r0) * i / n) * math.cos(math.radians(start) + dirn * turns * 2 * math.pi * i / n),
             y + (r0 + (r1 - r0) * i / n) * math.sin(math.radians(start) + dirn * turns * 2 * math.pi * i / n),
             w0 + (w1 - w0) * i / n) for i in range(n + 1)]
def claw(x, y, a, s=1):
    """Foot with three hooked toes pointing down; a turns clockwise."""
    g = U(O(0, 0, 13), T('0,0,20 -24,12,18 -36,36,0'), T('0,0,20 -2,26,19 4,52,0'), T('0,0,20 22,12,18 34,34,0'))
    return mv(rot(sc(g, s, 0, 0), a, 0, 0), x, y)

class Fig:
    def __init__(s): s.ink = Polygon()
    def add(s, *g, gap=None):
        gap = S['gap'] if gap is None else gap
        for q in g:
            q = ok(q)
            s.ink = (s.ink.difference(q.buffer(gap, 12)) if gap else s.ink).union(q)
        return s
    def two(s, *g, gap=None):
        """Adds the layer and its mirror image as one layer."""
        for q in g: s.add(both(q), gap=gap)
        return s
    def cut(s, *g):
        s.ink = s.ink.difference(unary_union(list(g))); return s
    def cut2(s, *g): return s.cut(*[both(q) for q in g])

def polys(g):
    if g.is_empty: return []
    return [p for p in (g.geoms if hasattr(g, 'geoms') else [g]) if p.geom_type == 'Polygon']
def clean(g, d=MIN):
    """Closes the gaps and drops the slivers thinner than d, keeping sharp corners."""
    k = dict(join_style='mitre', mitre_limit=4)
    r = d / 2
    for _ in range(2):
        g = g.simplify(.15)
        g = g.buffer(r, **k).buffer(-r, **k)
        g = g.buffer(-r, **k).buffer(r, **k)
    out = []
    for p in polys(g):
        if p.area < 170: continue
        out.append(Polygon(p.exterior, [h for h in p.interiors if Polygon(h).area > 130]))
    return unary_union(out)
def draw(id):
    """The finished figure: drawn twice, so its gaps come out GAP wide once it is scaled to fill the square."""
    fn, sym = FIGS[id][2:]
    def size(g): x0, y0, x1, y1 = g.bounds; return max(x1 - x0, y1 - y0)
    S['gap'] = GAP; g = fn().ink
    S['gap'] = GAP * size(g) / FILL; g = fn().ink
    for i in range(3):   # cleaning can shorten a tip: fit again
        x0, y0, x1, y1 = g.bounds; k = FILL / max(x1 - x0, y1 - y0)
        g = af.affine_transform(g, [k, 0, 0, k, 256 - k * (x0 + x1) / 2, 256 - k * (y0 + y1) / 2])
        g = clean(g)
        if sym: g = both(g.intersection(box(255.9, 0, 512, 512)))
    return g.simplify(.2)
def svg(g):
    d = ''
    for p in polys(g):
        for c in (p.exterior, *p.interiors):
            d += 'M' + 'L'.join(f'{x:.1f} {y:.1f}' for x, y in c.coords[:-1]) + 'Z'
    return ('<svg xmlns="http://www.w3.org/2000/svg" viewBox="0 0 512 512"><rect width="512" height="512" fill="#000"/>'
            f'<path fill="#fff" fill-rule="evenodd" d="{d}"/></svg>')
