"""Labelled sheets of armas_kit.py's renders: docs/galeria/armas/kit_nuevo/*.jpg. Run with the system Python (Pillow)."""
import os

from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__))))
GAL = os.path.join(ROOT, "docs", "galeria", "armas")
OUT = os.path.join(GAL, "kit_nuevo")
TILES = os.path.join(ROOT, "herramientas", "blender", "salida", "Armas", "_tiles")
BG, INK, BLUE = (40, 42, 47), (235, 235, 235), (110, 165, 255)


def font(s):
    return ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", s)


def tile(name, w, h):
    """Rendered tile filling w x h (centre crop)."""
    im = Image.open(os.path.join(TILES, name + ".png")).convert("RGB")
    k = max(w / im.width, h / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    x, y = (im.width - w) // 2, (im.height - h) // 2
    return im.crop((x, y, x + w, y + h))


def whole(name, w, h):
    """Rendered tile complete inside w x h, on its own backdrop."""
    im = Image.open(os.path.join(TILES, name + ".png")).convert("RGB")
    out = Image.new("RGB", (w, h), im.getpixel((3, 3)))
    k = min(w / im.width, h / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    out.paste(im, ((w - im.width) // 2, (h - im.height) // 2))
    return out


def old(name, col, half, w, h):
    im = Image.open(os.path.join(GAL, name)).convert("RGB")
    c = col * 300 + 150
    im = im.crop((c - half, 40, c + half, 400))
    k = min(w / im.width, h / im.height)
    im = im.resize((round(im.width * k), round(im.height * k)), Image.LANCZOS)
    out = Image.new("RGB", (w, h), (51, 53, 60))
    out.paste(im, ((w - im.width) // 2, (h - im.height) // 2))
    return out


def sheet(fname, title, rows):
    """rows: lists of (image, label); every row as tall as its images, 8 px apart."""
    W = max(sum(i.width + 8 for i, _ in r) + 8 for r in rows)
    H = 62 + sum(r[0][0].height + 48 for r in rows)
    out = Image.new("RGB", (W, H), BG)
    d = ImageDraw.Draw(out)
    d.text((16, 12), title, INK, font(30))
    y = 62
    for r in rows:
        x = 8
        for im, label in r:
            out.paste(im, (x, y))
            d.text((x + 6, y + im.height + 6), label, BLUE if "Rara" in label or "Raro" in label else INK, font(22))
            x += im.width + 8
        y += r[0][0].height + 48
    os.makedirs(OUT, exist_ok=True)
    if out.width > 1600:
        out = out.resize((1600, round(out.height * 1600 / out.width)), Image.LANCZOS)
    out.save(os.path.join(OUT, fname), quality=91)


if __name__ == "__main__":
    sheet("comparacion.jpg", "Espada y escudo: ahora y nuevo", [
        [(old("00_Sword.png", 0, 75, 290, 760), "Ahora · Común"), (old("00_Sword.png", 3, 75, 290, 760), "Ahora · Rara"),
         (whole("e_comun", 480, 760), "Nuevo · Común (hierro)"), (whole("e_rara", 480, 760), "Nuevo · Rara (acero)")],
        [(old("13_Shield.png", 0, 110, 290, 500), "Ahora · Común"), (old("13_Shield.png", 3, 110, 290, 500), "Ahora · Raro"),
         (tile("s_comun", 480, 500), "Nuevo · Común"), (tile("s_rara", 480, 500), "Nuevo · Raro")]])
    sheet("espada_detalle.jpg", "Espada nueva: detalle", [
        [(tile("e_rara_puno", 620, 560), "Rara: guarda, puño y pomo"), (tile("e_rara_hoja", 460, 560), "Rara: recazo, grabado y canal"), (tile("e_rara_punta", 460, 560), "Rara: punta y filo gastado")],
        [(tile("e_comun_puno", 620, 560), "Común: guarda, puño y pomo"), (tile("e_comun_hoja", 460, 560), "Común: hoja"), (tile("e_comun_punta", 460, 560), "Común: punta")]])
    sheet("escudo_detalle.jpg", "Escudo nuevo: detalle", [
        [(whole("s_rara_frente", 560, 540), "Raro: frente"), (whole("s_rara_dorso", 560, 540), "Raro: dorso con correas"), (whole("s_rara_perfil", 400, 540), "Raro: perfil")],
        [(tile("s_rara_figura", 380, 400), "Raro: figura en relieve"), (tile("s_rara_borde", 380, 400), "Raro: borde y cantonera"), (tile("s_rara_punta", 380, 400), "Raro: contera"), (tile("s_rara_correas", 372, 400), "Raro: correas y hebilla")],
        [(whole("s_comun_frente", 560, 460), "Común: frente"), (whole("s_comun_dorso", 560, 460), "Común: dorso con mango"), (whole("s_comun_perfil", 400, 460), "Común: perfil")]])
    if os.path.exists(os.path.join(TILES, "mano_frente.png")):
        sheet("en_mano.jpg", "En la mano, con las Placas del Caballero", [
            [(tile("mano_frente", 520, 700), "Rara: de frente"), (tile("mano_heroe", 520, 700), "Rara: de tres cuartos"), (tile("mano_lado", 520, 700), "Rara: de espaldas")],
            [(tile("mano_puno", 784, 480), "Rara: mano en el puño"), (tile("mano_escudo", 784, 480), "Raro: brazo en las correas")]])
