"""Low vs high graphics sheet: docs/galeria/estilo/graficos_bajo_vs_alto.jpg.
Inputs come from the PlayMode test DemoShotGalleryTests.CaptureLowVersusHigh.
Run: python herramientas/hoja_graficos.py
"""
import os
from PIL import Image, ImageDraw, ImageFont

DIR = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "docs", "galeria", "estilo")
F = lambda s, b=False: ImageFont.truetype("C:/Windows/Fonts/arialbd.ttf" if b else "C:/Windows/Fonts/arial.ttf", s)
CROPS = [  # (box in the 1920x1080 shot, caption)
    ((1380, 560, 1900, 780), "Adoquín lejano (filtrado anisotrópico)"),
    ((980, 560, 1360, 780), "Grupo (sombras, oclusión ambiental)"),
    ((560, 480, 960, 700), "Puerta y armaduras (sombras suaves, contornos)"),
]
W, PAD, BG = 960, 16, (24, 26, 32)

low, high = (Image.open(os.path.join(DIR, f"graficos_{n}.jpg")).convert("RGB") for n in ("bajo", "alto"))
full_h = round(W * low.height / low.width)
heights = [round(W * (b[3] - b[1]) / (b[2] - b[0])) for b, _ in CROPS]
sheet = Image.new("RGB", (W * 2 + PAD * 3, 80 + full_h + 50 + sum(heights) + len(CROPS) * 40 + 30), BG)
d = ImageDraw.Draw(sheet)
d.text((PAD, 18), "Guildmaster Respawn · gráficos Bajo vs Alto (misma escena, mismo momento)", font=F(30, True), fill=(240, 200, 110))
for i, (img, label) in enumerate(((low, "BAJO"), (high, "ALTO"))):
    x = PAD + i * (W + PAD)
    sheet.paste(img.resize((W, full_h), Image.LANCZOS), (x, 80))
    d.rounded_rectangle((x + 10, 90, x + 120, 130), 6, fill=(0, 0, 0))
    d.text((x + 22, 94), label, font=F(28, True), fill="white")
y = 80 + full_h + 40
for (box, cap), crop_h in zip(CROPS, heights):
    d.text((PAD, y - 30), cap, font=F(20, True), fill="white")
    for i, img in enumerate((low, high)):
        c = img.crop(box)
        sheet.paste(c.resize((W, crop_h), Image.LANCZOS), (PAD + i * (W + PAD), y))
    y += crop_h + 40
d.text((PAD, sheet.height - 28), "Foto fija: no muestra física de pelo y telas ni el suavizado en movimiento.", font=F(16), fill=(150, 155, 165))
sheet.save(os.path.join(DIR, "graficos_bajo_vs_alto.jpg"), quality=90)
print("ok", sheet.size)
