"""Close-up mock-up of painted underwear materials at the leg opening, on toon-lit skin, to show the author
before building. Uses only textures already approved (stockings and armour).
python -I muestra_ropa_interior.py <hoy.png> <out.png>"""
import gc
import sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

D = "E:/GremioAventureros/herramientas/blender/descargas/"
N = 720  # render px, shown at T
T = 480
TILE_M = 0.12  # the tile shows 12 cm of body
f32 = np.float32


def load(p, mode="L"):
    return (np.asarray(Image.open(D + p).convert(mode)).astype(f32) / 255.0)


JERSEY_N = load("medias_2026-11-25/polyhaven_2k/cotton_jersey_nor_gl_2k.png", "RGB") * 2 - 1
KNIT_N = load("medias_2026-11-25/polyhaven_2k/jersey_melange_nor_gl_2k.png", "RGB") * 2 - 1
SATIN_N = load("polyhaven/crepe_satin_nor_gl_1k.jpg", "RGB") * 2 - 1
LACE_FLORAL = load("polyhaven/floral_jacquard_albedo_1k.jpg")
LACE_GEO = load("medias_2026-11-25/3dtextures_lace050/Fabric_Lace_050_opacity.png")
FL_LO, FL_HI = np.percentile(LACE_FLORAL, [58, 80])


def m(v):  # metres to tile units
    return v / TILE_M


def sample(tex, u, v):
    h, w = tex.shape[:2]
    return tex[(np.floor(v * h).astype(int)) % h, (np.floor(u * w).astype(int)) % w]


def norm(v):
    return v / np.maximum(np.linalg.norm(v, axis=-1, keepdims=True), 1e-6)


def smooth(a, b, x):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


y, x = (np.mgrid[0:N, 0:N].astype(f32) / N)
# a broad curve of the lower buttock, falling away to the lower right
H0 = m(0.16) * np.sqrt(np.clip(1 - ((x + 0.05) / 1.45) ** 2 - ((y + 0.1) / 1.45) ** 2, 0, 1))
edge_y = 0.78 - 0.55 * x + 0.25 * (x - 0.4) ** 2  # the leg opening, rising toward the hip
d = edge_y - y  # >0 inside the garment, tile units
s_along = x * np.sqrt(1 + 0.55 ** 2)  # arc length along the edge, for textures that follow it
L = norm(np.array([-0.45, -0.55, 0.70], f32))
V = np.array([0, 0, 1], f32)
SKIN_LIT = np.array([1.00, 0.85, 0.77], f32)
SKIN_SHADE = np.array([0.90, 0.62, 0.57], f32)


def normals(h, detail=None, strength=1.0):
    gy, gx = np.gradient(h * N)
    n = norm(np.stack([-gx, -gy, np.ones_like(h)], -1))
    if detail is not None:
        s = np.broadcast_to(np.asarray(strength, f32), h.shape)
        n = norm(n + np.stack([detail[..., 0] * s, -detail[..., 1] * s, np.zeros_like(h)], -1))
    return n


def toon(n, lit, shade):
    t = smooth(-0.02, 0.12, n @ L)[..., None]
    return shade * (1 - t) + lit * t


def spec(n, power, k):
    return (k * np.clip(n @ norm(L + V), 0, 1) ** power)[..., None]


def rim(n, k):
    return (k * (1 - np.clip(n[..., 2], 0, 1)) ** 3)[..., None]


def skin_with_elastic(dent_m, swell_m, crease_w_m, swell_w_m):
    """Skin height with the crease under the elastic and the soft swell just outside it."""
    return H0 - m(dent_m) * np.exp(-(d / m(crease_w_m)) ** 2) + m(swell_m) * np.exp(-((d + m(swell_w_m)) / m(swell_w_m)) ** 2)


CREASE_DARK = 0.28  # occlusion in the fold under the elastic, like the stocking band groove
SWELL_LIGHT = 0.06


def shade_skin(h, crease_w_m=0.0, swell_w_m=0.0):
    n = normals(h)
    c = toon(n, SKIN_LIT, SKIN_SHADE) + rim(n, 0.15) * np.array([1.0, 0.7, 0.6], f32)
    if crease_w_m > 0:
        out = d < 0
        c = c * (1 - CREASE_DARK * np.where(out, np.exp(-(d / m(crease_w_m * 1.6)) ** 2), 0))[..., None]
        c = c + (SWELL_LIGHT * np.where(out, np.exp(-((d + m(swell_w_m)) / m(swell_w_m)) ** 2), 0))[..., None]
    return c, n


def basic():
    """Black cotton-elastane: soft knit sheen, ribbed elastic with relief and a twin-needle stitch."""
    band_w = m(0.009)
    h = skin_with_elastic(0.0012, 0.0010, 0.0012, 0.004)
    skin, _ = shade_skin(h, 0.0012, 0.004)
    band = (d > 0) & (d < band_w)
    rib = 0.5 + 0.5 * np.cos(np.clip(d / band_w, 0, 1) * np.pi * 2)  # elastic rolls up at its two edges
    hb = h + np.where(d > 0, m(0.0006), 0) + np.where(band, m(0.0006) * rib, 0)
    det = np.where(band[..., None], sample(JERSEY_N, s_along * 4, d * 4 * 2.5), sample(KNIT_N, x * 2.5, y * 2.5))
    n = normals(hb, det, np.where(band, 1.4, 0.5))
    col = toon(n, np.where(band[..., None], 0.12, 0.075) * np.array([1, 0.96, 1.1], f32), np.array([0.022, 0.02, 0.028], f32))
    col = col + spec(n, 26, 0.20) * np.array([0.7, 0.7, 0.8], f32) + rim(n, 0.3) * np.array([0.55, 0.55, 0.65], f32)
    for off in (band_w + m(0.0018), band_w + m(0.0040)):
        st = (np.abs(d - off) < m(0.00035)) & (np.mod(s_along * TILE_M / 0.0025, 1) < 0.65)
        col = np.where(st[..., None], col * 0.4 + 0.16, col)
    a = smooth(-0.002, 0.002, d)[..., None]
    return skin * (1 - a) + col * a


def lace():
    """Black floral lace over skin on a sheer ground, with an eyelash scallop edge."""
    h = skin_with_elastic(0.0005, 0.0004, 0.0008, 0.003)  # lace barely presses
    skin, skin_n = shade_skin(h, 0.0007, 0.003)
    rep = TILE_M / 0.10  # floral repeat ~7 cm
    motif = smooth(FL_LO, FL_HI, sample(LACE_FLORAL, x * rep, y * rep))
    ph = np.mod(s_along * TILE_M / 0.018, 1)  # one scallop every 18 mm
    scallop = m(0.005) * np.sqrt(np.clip(1 - ((ph - 0.5) / 0.5) ** 2, 0, 1))
    e = d + scallop  # the lobes hang below the line
    border = (e > 0) & (e < m(0.007))
    geo = sample(LACE_GEO, s_along * TILE_M / 0.02, d * TILE_M / 0.02) > 0.5
    lash = (e > -m(0.002)) & (e < 0) & (np.abs(np.mod(s_along * TILE_M / 0.0016, 1) - 0.5) < 0.18)
    thread = np.where(border, geo, motif > 0.5) | lash | ((e > m(0.0055)) & (e < m(0.0072)))
    thread = thread & (e > -m(0.002))
    gy, gx = np.gradient(thread.astype(f32) * m(0.0006) * N)
    n = norm(skin_n + np.stack([-gx, -gy, np.zeros_like(gx)], -1) * 0.6)
    col = toon(n, np.array([0.07, 0.06, 0.08], f32), np.array([0.02, 0.018, 0.024], f32)) + spec(n, 20, 0.22) * 0.8
    net_p = TILE_M / 0.0012  # 1.2 mm tulle cells
    net = (np.minimum(np.mod(x * net_p, 1), np.mod((x * 0.5 + y * 0.866) * net_p, 1)) < 0.16)
    under = np.where((e > 0)[..., None], skin * (0.80 - 0.18 * net[..., None]), skin)
    return np.where(thread[..., None], col, under)


def satin_white():
    """White satin with a soft sheen band and a picot lace trim at the leg."""
    band_w = m(0.010)
    h = skin_with_elastic(0.0010, 0.0008, 0.0010, 0.0035)
    skin, skin_n = shade_skin(h, 0.0010, 0.0035)
    hb = h + np.where(d > 0, m(0.0006), 0)
    n = normals(hb, sample(SATIN_N, x * 3, y * 3), 2.5)
    tang = norm(np.stack([np.ones_like(x), np.full_like(x, -0.55), np.zeros_like(x)], -1))
    th = np.abs((tang * norm(L + V)).sum(-1))
    aniso = (0.16 * np.clip(1 - th, 0, 1) ** 8)[..., None]  # satin: broad sheen across the weave
    col = toon(n, np.array([0.84, 0.82, 0.85], f32), np.array([0.62, 0.61, 0.74], f32)) + spec(n, 60, 0.18) + spec(n, 8, 0.08) + aniso
    trim = (d > 0) & (d < band_w)
    geo = sample(LACE_GEO, s_along * TILE_M / 0.016, d * TILE_M / 0.016) > 0.45
    picot = (d > -m(0.0015)) & (d <= 0) & (np.mod(s_along * TILE_M / 0.004, 1) < 0.45)
    lace_col = toon(skin_n, np.array([0.95, 0.93, 0.95], f32), np.array([0.72, 0.71, 0.82], f32))
    out = np.where((d > 0)[..., None], col, skin)
    out = np.where(trim[..., None], np.where(geo[..., None], lace_col, skin * 0.93 + 0.05), out)
    return np.where(picot[..., None], lace_col, out)


def micro():
    """Glossy nylon microbikini with a rolled cord edge."""
    cord_w = m(0.004)
    h = skin_with_elastic(0.0010, 0.0007, 0.0008, 0.0025)
    skin, _ = shade_skin(h, 0.0008, 0.0025)
    cord = (d > 0) & (d < cord_w)
    hc = h + np.where(d > 0, m(0.0004), 0) + np.where(cord, m(0.0018) * np.sin(np.clip(d / cord_w, 0, 1) * np.pi), 0)
    n = normals(hc, sample(KNIT_N, x * 3, y * 3), np.where(cord, 0.05, 0.25))
    col = toon(n, np.array([0.82, 0.07, 0.13], f32), np.array([0.40, 0.02, 0.07], f32))
    col = col + spec(n, 70, 0.8) + spec(n, 10, 0.10) + rim(n, 0.3) * np.array([1, 0.5, 0.6], f32)
    a = smooth(-0.002, 0.002, d)[..., None]
    return skin * (1 - a) + col * a


def tulle():
    """Babydoll: sheer pink tulle over skin, ruffled hem with a satin ribbon."""
    skin, _ = shade_skin(H0)
    wave = np.sin(s_along * TILE_M / 0.025 * 2 * np.pi)
    hem = d - m(0.004) * (0.5 + 0.5 * wave)
    fn = normals(H0 + m(0.002) * np.sin(s_along * TILE_M / 0.025 * 2 * np.pi + 1.2) * smooth(m(0.03), 0, d))
    net_p = TILE_M / 0.0009
    net = (np.minimum(np.mod(x * net_p, 1), np.mod((x * 0.5 - y * 0.866) * net_p, 1)) < 0.2).astype(f32)
    pink = np.array([1.0, 0.55, 0.72], f32)
    sheer = np.clip(0.40 + 0.25 * net + 6 * 0.25 * (1 - (fn @ V)), 0, 0.9)[..., None]  # thicker at grazing folds
    tint = skin * (1 - sheer) + skin * pink * sheer + spec(fn, 24, 0.18)
    ribbon = (d > m(0.012)) & (d < m(0.017))
    rb = toon(fn, np.array([0.95, 0.45, 0.62], f32), np.array([0.62, 0.22, 0.38], f32)) + spec(fn, 50, 0.4)
    out = np.where((hem > 0)[..., None], tint, skin)
    return np.where(ribbon[..., None], rb, out)


def finish(arr):
    gc.collect()
    im = Image.fromarray((np.clip(arr, 0, 1) * 255).astype(np.uint8), "RGB")
    return im.resize((T, T), Image.LANCZOS)


labels = [
    (None, "Hoy: la del cuerpo (plana, dibujada)"),
    (basic, "Básica negra (por defecto): punto con brillo, elástico\nque enrolla el borde, costura doble, piel hundida"),
    (lace, "Encaje floral negro sobre tul: la piel se ve a través,\nborde festoneado con pestañas"),
    (satin_white, "Satén blanco con brillo que corre por la tela\ny puntilla de encaje en la pierna"),
    (micro, "Microbikini de nylon brillante\ncon cordón enrollado en el borde"),
    (tulle, "Babydoll: tul rosa transparente, volado\nen el ruedo y cinta de satén"),
]
sheet = Image.new("RGB", (T * 3, (T + 64) * 2), (30, 30, 36))
font = ImageFont.truetype("C:/Windows/Fonts/arial.ttf", 18)
dr = ImageDraw.Draw(sheet)
for i, (fn, lab) in enumerate(labels):
    cx, cy = (i % 3) * T, (i // 3) * (T + 64)
    if fn is None:
        im = Image.open(sys.argv[1]).convert("RGB")
        sc = T / min(im.width, im.height) * 1.6
        im = im.resize((int(im.width * sc), int(im.height * sc)), Image.LANCZOS)
        ox, oy = int(im.width * 0.12), int(im.height * 0.25)
        im = im.crop((ox, oy, ox + T, oy + T))
    else:
        im = finish(fn())
    sheet.paste(im, (cx, cy))
    dr.multiline_text((cx + 10, cy + T + 8), lab, fill=(235, 235, 235), font=font, spacing=4)
sheet.save(sys.argv[2])
print("ok", sheet.size)
