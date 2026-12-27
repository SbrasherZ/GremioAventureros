"""Painted maps of the sample hall (notices, map, banner, rug, crest). Own work, no third parties. System Python with Pillow."""
import math, os, random
from PIL import Image, ImageDraw, ImageFont, ImageFilter, ImageChops
OUT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "texturas"); os.makedirs(OUT, exist_ok=True)
F = lambda s, n="georgiab": ImageFont.truetype(f"C:/Windows/Fonts/{n}.ttf", s)
R = random.Random(5)
BLUE, GOLD, INK = (38, 62, 112), (214, 164, 72), (58, 40, 26)


def grain(im, k=16, soft=1.2):
    n = Image.effect_noise(im.size, k * 4).filter(ImageFilter.GaussianBlur(soft)); b = Image.effect_noise((im.width // 24, im.height // 24), 60).resize(im.size, Image.BICUBIC)
    n = Image.blend(n, b, .45).point(lambda v: max(0, min(255, int(255 - abs(v - 128) * k / 14 - (v < 128) * 6))))
    return ImageChops.multiply(im.convert("RGB"), Image.merge("RGB", (n,) * 3))


def shield(w, h):
    """Points of a heater shield in a w x h box."""
    p = [(0, 0), (w / 2, h * .035), (w, 0)] + [(w / 2 + w / 2 * math.cos(t * math.pi / 2 / 14) ** .8, h * .42 + h * .58 * math.sin(t * math.pi / 2 / 14)) for t in range(15)]
    return p + [(w - x, y) for x, y in p[3:][::-1]]


def crest(s):
    """The guild's arms: blue and gold lozenges like today's crest, with a sword over them."""
    w, h = s, int(s * 1.2); im = Image.new("RGBA", (w, h)); d = ImageDraw.Draw(im); pts = shield(w - 1, h - 1)
    m = Image.new("L", (w, h)); ImageDraw.Draw(m).polygon(pts, fill=255)
    fld = Image.new("RGB", (w, h), BLUE); fd = ImageDraw.Draw(fld); q = w / 4
    for i in range(-1, 6):
        for j in range(-1, 8):
            cx, cy = i * q + q / 2, j * q * 1.25; fd.polygon([(cx, cy - q * .62), (cx + q / 2, cy), (cx, cy + q * .62), (cx - q / 2, cy)], fill=GOLD if (i + j) % 1 == 0 else BLUE)
    im.paste(fld, (0, 0), m); band = Image.new("L", (w, h)); ImageDraw.Draw(band).rectangle([w * .33, 0, w * .67, h], fill=255)
    im.paste((*BLUE, 255), (0, 0), ImageChops.multiply(band, m))
    c = w / 2; steel = (226, 226, 218)
    d.polygon([(c - w * .045, h * .30), (c + w * .045, h * .30), (c + w * .04, h * .80), (c, h * .88), (c - w * .04, h * .80)], fill=steel); d.line([(c, h * .31), (c, h * .82)], fill=(150, 150, 150), width=max(2, w // 90))
    d.rounded_rectangle([c - w * .13, h * .265, c + w * .13, h * .305], w * .02, fill=GOLD); d.rectangle([c - w * .02, h * .15, c + w * .02, h * .27], fill=(96, 54, 32)); d.ellipse([c - w * .035, h * .10, c + w * .035, h * .16], fill=GOLD)
    d.line(pts + pts[:1], fill=(150, 108, 44), width=max(4, w // 22), joint="curve"); d.line(pts + pts[:1], fill=GOLD, width=max(2, w // 40), joint="curve")
    return im


def crest_map():
    im = Image.new("RGB", (1024, 1228), BLUE); c = crest(1024); im.paste(c, (0, 0), c); grain(im, 8).save(os.path.join(OUT, "escudo.png"))


def banner():
    W, H = 1024, 2048; im = Image.new("RGB", (W, H), (34, 54, 98)); d = ImageDraw.Draw(im)
    for m, wd, col in ((40, 26, GOLD), (84, 6, GOLD)): d.rectangle([m, m, W - m, H - m], outline=col, width=wd)
    for y in range(150, H - 120, 130):
        for x in (W * .5,): pass
    c = crest(560); im.paste(c, ((W - 560) // 2, 430), c)
    for i, a in enumerate(range(-60, 61, 30)):
        x, y = W / 2 + math.sin(math.radians(a)) * 390, 700 - math.cos(math.radians(a)) * 470; r = 40 if i == 2 else 30
        d.polygon([(x + (r if k % 2 == 0 else r * .42) * math.sin(k * math.pi / 5), y - (r if k % 2 == 0 else r * .42) * math.cos(k * math.pi / 5)) for k in range(10)], fill=GOLD)
    for k in range(7):
        x = 160 + k * 117; d.polygon([(x, 1560), (x + 42, 1625), (x, 1690), (x - 42, 1625)], outline=GOLD, width=9)
    d.line([(110, 1500), (W - 110, 1500)], fill=GOLD, width=10); d.line([(110, 1750), (W - 110, 1750)], fill=GOLD, width=10)
    grain(im, 8).save(os.path.join(OUT, "estandarte.png"))


def rug():
    W, H = 1024, 4096; im = Image.new("RGB", (W, H), (112, 30, 28)); d = ImageDraw.Draw(im); cream = (206, 178, 124)
    d.rectangle([0, 0, W, H], outline=(30, 46, 84), width=110); d.rectangle([110, 110, W - 110, H - 110], outline=GOLD, width=14)
    def diamond(x, y, r, col): d.polygon([(x, y - r), (x + r, y), (x, y + r), (x - r, y)], fill=col)
    for i in range(1, 38):
        for x in (55, W - 55): diamond(x, i * H / 38, 34, GOLD if i % 2 else cream); diamond(x, i * H / 38, 15, (112, 30, 28))
    for i in range(1, 9):
        for y in (55, H - 55): diamond(i * W / 9, y, 34, GOLD if i % 2 else cream); diamond(i * W / 9, y, 15, (112, 30, 28))
    for i in range(6):
        y = 420 + i * 652; diamond(W / 2, y, 300, (30, 46, 84)); diamond(W / 2, y, 262, GOLD); diamond(W / 2, y, 246, (92, 24, 24)); diamond(W / 2, y, 130, cream); diamond(W / 2, y, 96, (30, 46, 84)); diamond(W / 2, y, 34, GOLD)
        for sx in (-1, 1):
            if i < 5: diamond(W / 2 + sx * 235, y + 326, 84, (30, 46, 84)); diamond(W / 2 + sx * 235, y + 326, 60, cream); diamond(W / 2 + sx * 235, y + 326, 28, (112, 30, 28))
    im = im.resize((256, 1024), Image.LANCZOS).resize((W, H), Image.NEAREST).filter(ImageFilter.GaussianBlur(1.2)) # knots
    grain(im, 12).save(os.path.join(OUT, "alfombra.png"))


def notices():
    """Atlas of 4 x 4 notices, 512 px each."""
    A = Image.new("RGB", (2048, 2048)); T = [("F", "LIMOS EN EL POZO", "limo"), ("F", "HIERBAS DEL RÍO", "hoja"), ("E", "LOBOS EN EL CAMINO", "lobo"), ("D", "SE BUSCA", "cara"), ("E", "ESCOLTA A ONDAR", "carro"), ("C", "CRIPTA SELLADA", "calavera"), ("F", "GATO PERDIDO", "gato"), ("B", "GUARIDA GOBLIN", "espadas"),
         ("D", "MINERAL DE HIERRO", "pico"), ("A", "¡DRAGÓN!", "dragon"), ("F", "CORREO URGENTE", "sobre"), ("C", "BESTIA DEL LAGO", "ola"), ("E", "HONGOS LUNARES", "hongo"), ("", "", "texto"), ("", "", "texto"), ("S", "TORRE NEGRA", "torre")]
    RC = {"F": (112, 104, 92), "E": (76, 118, 66), "D": (52, 96, 146), "C": (120, 66, 146), "B": (190, 104, 34), "A": (170, 36, 32), "S": (196, 146, 30), "": INK}
    for k, (rank, title, pic) in enumerate(T):
        base = R.choice([(236, 218, 178), (228, 206, 160), (242, 228, 194), (220, 196, 148)]); im = Image.new("RGB", (512, 512), base); d = ImageDraw.Draw(im); s = lambda *p: [(256 + x, 232 + y) for x, y in p]
        def lines(y, n):
            for i in range(n):
                x = 56
                while x < (430 if i < n - 1 else 280): w = R.randint(16, 58); d.line([(x, y + i * 27 + R.randint(-2, 2)), (min(x + w, 456), y + i * 27 + R.randint(-2, 2))], fill=INK, width=6); x += w + 13
        if pic == "texto": lines(70, 13)
        else:
            d.rectangle([24, 24, 488, 488], outline=INK, width=5); d.text((256, 72), title, font=F(44 if len(title) < 14 else 35), fill=INK, anchor="mm"); d.line([(60, 106), (452, 106)], fill=INK, width=4)
            G = dict(fill=INK)
            if pic == "limo": d.pieslice([166, 150, 346, 400], 180, 360, **G); d.rectangle([166, 272, 346, 296], **G); [d.ellipse([x, 220, x + 24, 252], fill=base) for x in (212, 276)]
            elif pic in ("hoja", "hongo"): d.ellipse([176, 150, 336, 230], **G); d.polygon(s((-18, 0), (18, 0), (28, 80), (-28, 80)), **G); [d.ellipse([x, y, x + 22, y + 16], fill=base) for x, y in ((206, 176), (262, 166), (300, 194))]
            elif pic == "lobo": d.polygon(s((-90, 60), (-70, -60), (-40, -20), (40, -20), (70, -60), (90, 60), (0, 90)), **G); d.ellipse([206, 238, 228, 252], fill=base); d.ellipse([284, 238, 306, 252], fill=base)
            elif pic == "gato": d.ellipse([196, 180, 316, 300], **G); d.polygon(s((-58, -20), (-56, -80), (-14, -46)), **G); d.polygon(s((58, -20), (56, -80), (14, -46)), **G); [d.ellipse([x, 226, x + 18, 250], fill=base) for x in (226, 268)]
            elif pic in ("cara", "calavera"): d.ellipse([186, 136, 326, 276], **G); d.rectangle([216, 256, 296, 306], **G); [d.ellipse([x, 196, x + 36, 236], fill=base) for x in (210, 266)]; [d.line([(x, 280), (x, 306)], fill=base, width=5) for x in (236, 256, 276)]
            elif pic in ("espadas", "pico"):
                for g in (-1, 1): d.line(s((-80 * g, -80), (80 * g, 70)), fill=INK, width=18); d.line(s((40 * g - 26 * g, 62), (40 * g + 40 * g, 6)), fill=INK, width=12)
            elif pic == "dragon": d.polygon(s((-150, -40), (-60, -70), (-20, -20), (0, -90), (20, -20), (60, -70), (150, -40), (90, 0), (50, 10), (20, 80), (0, 60), (-20, 80), (-50, 10), (-90, 0)), fill=(140, 28, 24))
            elif pic == "carro": d.rectangle([160, 180, 340, 250], **G); [d.ellipse([x, 236, x + 60, 296], outline=INK, width=12) for x in (176, 268)]; d.line([(340, 230), (390, 250)], fill=INK, width=10)
            elif pic == "sobre": d.rectangle([166, 160, 346, 290], outline=INK, width=10); d.line([(166, 160), (256, 236), (346, 160)], fill=INK, width=10)
            elif pic == "ola": [d.arc([120 + i * 70, 180 + (i % 2) * 20, 230 + i * 70, 290], 180, 360, fill=INK, width=14) for i in range(3)]; d.polygon(s((-10, -80), (30, -30), (-30, -20)), **G)
            elif pic == "torre": d.polygon(s((-40, 80), (-30, -60), (-44, -60), (-44, -96), (44, -96), (44, -60), (30, -60), (40, 80)), **G); d.rectangle([246, 200, 266, 236], fill=base)
            lines(336, 4); d.ellipse([388, 392, 478, 482], outline=RC[rank], width=9); d.text((433, 436), rank, font=F(62), fill=RC[rank], anchor="mm")
        e = Image.new("L", (512, 512), 255); ImageDraw.Draw(e).rectangle([10, 10, 502, 502], fill=0); e = e.filter(ImageFilter.GaussianBlur(26)).point(lambda v: v // 2)
        im.paste((150, 104, 54), (0, 0), e); A.paste(im, (k % 4 * 512, k // 4 * 512))
    grain(A, 7).save(os.path.join(OUT, "notas.png"))


def region():
    W, H = 2048, 1365; im = Image.new("RGB", (W, H), (226, 200, 150)); d = ImageDraw.Draw(im); d.rectangle([30, 30, W - 30, H - 30], outline=INK, width=8); d.rectangle([52, 52, W - 52, H - 52], outline=INK, width=3)
    coast = [(x, 1010 + 90 * math.sin(x / 170) + 50 * math.sin(x / 61)) for x in range(56, W - 52, 12)]; d.polygon(coast + [(W - 56, H - 56), (56, H - 56)], fill=(150, 170, 164)); d.line(coast, fill=INK, width=7)
    for i in range(16):
        x, y = 260 + i * 62 + R.randint(-20, 20), 260 + R.randint(-70, 70); r = R.randint(46, 84); d.polygon([(x - r, y + r), (x, y - r), (x + r, y + r)], fill=(204, 176, 128), outline=INK, width=6); d.polygon([(x, y - r), (x + r, y + r), (x + r * .2, y + r * .5)], fill=(134, 104, 72))
    for i in range(70):
        x, y = R.gauss(1560, 120), R.gauss(680, 90); d.polygon([(x - 20, y + 26), (x, y - 34), (x + 20, y + 26)], fill=(98, 116, 70), outline=INK, width=3)
    riv = [(760 + 130 * math.sin(t / 5) + t * 9, 330 + t * 17) for t in range(42)]; d.line(riv, fill=(96, 128, 140), width=16, joint="curve")
    for x, y, n in ((980, 700, "GREMIO"), (420, 760, "Ondar"), (1360, 420, "Cripta"), (1690, 860, "Bosque Viejo"), (560, 470, "Mina")):
        d.rectangle([x - 22, y - 16, x + 22, y + 22], fill=(150, 48, 40), outline=INK, width=5); d.polygon([(x - 30, y - 16), (x, y - 50), (x + 30, y - 16)], fill=(150, 48, 40), outline=INK, width=5); d.text((x, y + 52), n, font=F(40), fill=INK, anchor="mm")
    p = [(980, 700), (820, 690), (640, 730), (420, 760)]
    for a, b in zip(p, p[1:]):
        for t in range(0, 8, 2): d.line([(a[0] + (b[0] - a[0]) * t / 8, a[1] + (b[1] - a[1]) * t / 8), (a[0] + (b[0] - a[0]) * (t + 1) / 8, a[1] + (b[1] - a[1]) * (t + 1) / 8)], fill=(150, 48, 40), width=8)
    d.text((W / 2, 126), "TIERRAS DEL GREMIO", font=F(76), fill=INK, anchor="mm"); cx, cy = 1800, 1180
    for k in range(8): a, r = k * math.pi / 4, (100 if k % 2 == 0 else 54); d.polygon([(cx + r * math.sin(a), cy - r * math.cos(a)), (cx + 16 * math.sin(a + .8), cy - 16 * math.cos(a + .8)), (cx, cy), (cx + 16 * math.sin(a - .8), cy - 16 * math.cos(a - .8))], fill=INK)
    grain(im, 9).save(os.path.join(OUT, "mapa.png"))


crest_map(); banner(); rug(); notices(); region()
if __name__ == "__main__":
    W = Image.new("RGB", (1900, 640)); x = 0
    for n in ("escudo", "estandarte", "alfombra", "notas", "mapa"): i = Image.open(os.path.join(OUT, n + ".png")); i.thumbnail((640, 640)); W.paste(i, (x, 0)); x += i.width + 8
    W.save(os.path.join(os.environ.get("TEMP", "."), "tex_propias.jpg"))
