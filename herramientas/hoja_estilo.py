"""Style sheets for the art-direction proposal (docs/borradores/estilo_visual_unico.md).

Builds two images in docs/galeria/estilo/ from existing gallery captures:
  diagnostico.jpg  - where the current looks clash, tagged per capture
  direcciones.jpg  - the same scenes as they are and through three rough filters
The filters only hint at mood and palette; they cannot fix geometry (capsule animals stay capsules).
Run: python herramientas/hoja_estilo.py
"""
import os
import cv2
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
GAL = os.path.join(ROOT, "docs", "galeria")
OUT = os.path.join(GAL, "estilo")
FONT = "C:/Windows/Fonts/arial.ttf"
FONT_B = "C:/Windows/Fonts/arialbd.ttf"

TAGS = {  # look -> chip colour
    "Escaneado 2K": (46, 140, 70),
    "Anime toon": (140, 70, 170),
    "Plano sin textura": (110, 110, 110),
    "Hecho por código": (190, 60, 50),
    "Toon/caricatura": (210, 130, 30),
}

DIAG = [
    ("demo/gremio_mostrador.jpg", "Sala del gremio",
     ["Escaneado 2K", "Plano sin textura", "Anime toon"],
     "Mostrador de piedra escaneada; revoque y vigas de color liso; personajes anime."),
    ("demo/gremio_plaza.jpg", "Plaza y pueblo",
     ["Escaneado 2K", "Plano sin textura", "Anime toon"],
     "Adoquín y tejas escaneados; postigos naranjas y revoque planos."),
    ("encargos_vegetacion_unity.jpg", "Bosque",
     ["Escaneado 2K", "Hecho por código"],
     "Árboles casi fotográficos; escudo y mano en primer plano sin textura."),
    ("caza_animales.jpg", "Animales",
     ["Escaneado 2K", "Hecho por código"],
     "Ciervo, jabalí, conejo y oveja de cápsulas sobre pasto escaneado."),
    ("combate/10_oleada_mixta_primera_persona.jpg", "Arena",
     ["Toon/caricatura", "Plano sin textura", "Hecho por código"],
     "Muro dibujado, arena lisa, goblin de piezas, limo caricatura."),
    ("encargos_goblin_elite.jpg", "Goblins en la hierba",
     ["Escaneado 2K", "Hecho por código"],
     "Cascos de plástico brillante dentro de hierba escaneada."),
]

SCENES = ["demo/gremio_mostrador.jpg", "demo/gremio_plaza.jpg", "caza_animales.jpg"]


def font(size, bold=False):
    return ImageFont.truetype(FONT_B if bold else FONT, size)


CROPS = {  # captures that hold more than one view or a caption strip
    "encargos_vegetacion_unity.jpg": (0, 0, 640, 360),
    "encargos_goblin_elite.jpg": (0, 52, 780, 410),
}


def fit(path, w, h):
    img = Image.open(os.path.join(GAL, path)).convert("RGB")
    if path in CROPS:
        img = img.crop(CROPS[path])
    r = max(w / img.width, h / img.height)
    img = img.resize((round(img.width * r), round(img.height * r)), Image.LANCZOS)
    x, y = (img.width - w) // 2, (img.height - h) // 2
    return img.crop((x, y, x + w, y + h))


def diagnostico():
    tw, th, cap = 640, 360, 96
    sheet = Image.new("RGB", (tw * 3, 70 + (th + cap) * 2), (24, 26, 32))
    d = ImageDraw.Draw(sheet)
    d.text((20, 18), "Diagnóstico: cuatro estilos a la vez", font=font(34, True), fill=(240, 200, 110))
    x0 = 700
    for name, col in TAGS.items():  # legend
        w = d.textlength(name, font=font(18)) + 20
        d.rounded_rectangle((x0, 24, x0 + w, 52), 6, fill=col)
        d.text((x0 + 10, 27), name, font=font(18), fill="white")
        x0 += w + 10
    for i, (path, title, tags, note) in enumerate(DIAG):
        x, y = (i % 3) * tw, 70 + (i // 3) * (th + cap)
        sheet.paste(fit(path, tw, th), (x, y))
        d.rectangle((x, y, x + tw - 1, y + th - 1), outline=(24, 26, 32), width=3)
        d.text((x + 12, y + th + 6), title, font=font(22, True), fill="white")
        cx = x + 12 + d.textlength(title, font=font(22, True)) + 12
        for t in tags:
            w = d.textlength(t, font=font(15)) + 14
            d.rounded_rectangle((cx, y + th + 8, cx + w, y + th + 30), 5, fill=TAGS[t])
            d.text((cx + 7, y + th + 10), t, font=font(15), fill="white")
            cx += w + 6
        d.text((x + 12, y + th + 42), note, font=font(16), fill=(200, 205, 215))
    return sheet


def grade(bgr, sat=0.85, warm=8, contrast=1.12):
    """One shared colour grade: a bit less saturation, warm light, gentle S-curve, vignette."""
    hsv = cv2.cvtColor(bgr, cv2.COLOR_BGR2HSV).astype(np.float32)
    hsv[..., 1] *= sat
    out = cv2.cvtColor(np.clip(hsv, 0, 255).astype(np.uint8), cv2.COLOR_HSV2BGR).astype(np.float32)
    out[..., 2] += warm
    out[..., 0] -= warm
    out = (out - 128) * contrast + 128
    h, w = out.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w]
    v = 1 - 0.35 * (((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2) / 2
    return np.clip(out * v[..., None], 0, 255).astype(np.uint8)


def painted(bgr):
    """Hand-painted / anime hint: flat colour areas, brighter and more saturated, thin soft ink on big shapes."""
    flat = cv2.stylization(bgr, sigma_s=90, sigma_r=0.6)
    q = flat.copy()
    smooth = cv2.bilateralFilter(cv2.cvtColor(bgr, cv2.COLOR_BGR2GRAY), 9, 60, 60)
    edges = cv2.Canny(smooth, 120, 240) > 0
    q[edges] = (q[edges] * 0.55).astype(np.uint8)
    hsv = cv2.cvtColor(q, cv2.COLOR_BGR2HSV).astype(np.float32)
    hsv[..., 1] *= 1.25
    hsv[..., 2] = hsv[..., 2] * 1.1 + 12
    return cv2.cvtColor(np.clip(hsv, 0, 255).astype(np.uint8), cv2.COLOR_HSV2BGR)


def hybrid(bgr):
    """Stylised realism: scanned detail kept but calmer, warm soft light with a little bloom."""
    soft = cv2.edgePreservingFilter(bgr, flags=cv2.RECURS_FILTER, sigma_s=40, sigma_r=0.3)
    mix = cv2.addWeighted(bgr, 0.3, soft, 0.7, 0)
    bright = cv2.GaussianBlur(np.clip(mix.astype(np.int16) - 150, 0, 255).astype(np.uint8), (0, 0), 12)
    mix = cv2.add(mix, (bright * 0.8).astype(np.uint8))
    return grade(mix, sat=1.12, warm=12, contrast=1.05)


def direcciones():
    tw, th = 480, 300
    cols = [("Hoy", None), ("A · Escaneado unificado", lambda b: grade(b, sat=0.8, warm=3, contrast=1.18)),
            ("B · Anime pintado", painted), ("C · Realista estilizado", hybrid)]
    sheet = Image.new("RGB", (tw * 4, 120 + th * len(SCENES) + 40), (24, 26, 32))
    d = ImageDraw.Draw(sheet)
    d.text((20, 14), "Tres direcciones (filtro aproximado sobre capturas reales)", font=font(30, True),
           fill=(240, 200, 110))
    d.text((20, 54), "Solo muestra luz, color y tratamiento de superficie. No arregla formas: "
           "los animales de cápsulas siguen siéndolo hasta reemplazarlos.", font=font(17), fill=(200, 205, 215))
    for c, (label, _) in enumerate(cols):
        d.text((c * tw + 12, 88), label, font=font(21, True), fill="white")
    for r, path in enumerate(SCENES):
        base = cv2.cvtColor(np.array(fit(path, tw * 2, th * 2)), cv2.COLOR_RGB2BGR)
        for c, (_, fx) in enumerate(cols):
            img = base if fx is None else fx(base)
            tile = Image.fromarray(cv2.cvtColor(img, cv2.COLOR_BGR2RGB)).resize((tw, th), Image.LANCZOS)
            sheet.paste(tile, (c * tw, 120 + r * th))
            d.rectangle((c * tw, 120 + r * th, c * tw + tw - 1, 120 + r * th + th - 1),
                        outline=(24, 26, 32), width=3)
    d.text((20, sheet.height - 32), "Generado con herramientas/hoja_estilo.py", font=font(15), fill=(140, 145, 155))
    return sheet


if __name__ == "__main__":
    os.makedirs(OUT, exist_ok=True)
    diagnostico().save(os.path.join(OUT, "diagnostico.jpg"), quality=88)
    direcciones().save(os.path.join(OUT, "direcciones.jpg"), quality=88)
    print("ok", OUT)
