"""Side by side of the two looks, from salida/rincon/<view>_<A|B>.png.   python -B hoja_estilos.py   -> docs/galeria/gremio_nuevo/estilos_*.jpg"""
import os
from PIL import Image, ImageDraw, ImageFont
HERE = os.path.dirname(os.path.abspath(__file__)); IN = os.path.join(HERE, "salida", "rincon"); OUT = os.path.abspath(os.path.join(HERE, "..", "..", "..", "docs", "galeria", "gremio_nuevo"))
F = lambda s: ImageFont.truetype("C:/Windows/Fonts/segoeuib.ttf", s)
NAMES = {"A": "A · realista estilizado", "B": "B · anime con buenos gráficos"}


def sheet(name, views, w=1600):
    h = w * 9 // 16; W = Image.new("RGB", (2 * w + 12, 84 + len(views) * (h + 12) - 12), (24, 22, 26)); d = ImageDraw.Draw(W)
    for i, k in enumerate("AB"):
        d.text((i * (w + 12) + 28, 14), NAMES[k], font=F(44), fill=(245, 236, 220))
        for j, v in enumerate(views): W.paste(Image.open(os.path.join(IN, f"{v}_{k}.png")).convert("RGB").resize((w, h), Image.LANCZOS), (i * (w + 12), 84 + j * (h + 12)))
    W.save(os.path.join(OUT, name + ".jpg"), quality=92)


if __name__ == "__main__": sheet("estilos_rincon", ["rincon"]); sheet("estilos_detalle", ["mesa", "mostrador", "cara"], 1280)
