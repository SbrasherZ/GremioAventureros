# The goblin's maps for the game's look (docs/borradores/enemigos_rango_e.md, «Un solo estilo»): the hand-painted colour is
# dropped, only its values stay, low contrast and grey, so the game tints it and lays its scanned leather grain on top
# (GoblinModel.cs). The original normal maps keep the sculpted relief; the eyeball keeps its painted colour.
# python -I goblin_texturas.py
import os
import shutil

import numpy as np
from PIL import Image

HERE = os.path.dirname(os.path.abspath(__file__))
SRC = os.path.join(HERE, "descargas", "goblin_bagatir", "original", "textures")
OUT = os.path.normpath(os.path.join(HERE, "..", "..", "Juego", "Assets", "Resources", "Personajes", "goblin"))
SKIN_CONTRAST, SKIN_MEAN = 0.65, 0.86   # of the painted values; mean after (the tint brings the colour)
GEAR_CONTRAST, GEAR_MEAN = 0.9, 0.72
AO_POWER = 0.6


def lum(path):
    a = np.asarray(Image.open(path).convert("RGB"), dtype=np.float32) / 255
    return a @ np.array([0.299, 0.587, 0.114], dtype=np.float32)


def grey(l, contrast, mean, ao=None):
    v = 1 + contrast * (l / l.mean() - 1)
    if ao is not None:
        v *= ao ** AO_POWER
    v *= mean / v.mean()
    return Image.fromarray((np.clip(v, 0, 1) * 255).astype(np.uint8)).convert("RGB")


os.makedirs(OUT, exist_ok=True)
ao = np.asarray(Image.open(os.path.join(SRC, "Goblin_occlusion.png")).convert("L"), dtype=np.float32) / 255
grey(lum(os.path.join(SRC, "Goblin_Skin.png")), SKIN_CONTRAST, SKIN_MEAN, ao).save(os.path.join(OUT, "piel_base.png"))
shutil.copyfile(os.path.join(SRC, "Goblin_normalsx.png"), os.path.join(OUT, "piel_nor.png"))
shutil.copyfile(os.path.join(SRC, "Goblin_Skin.png"), os.path.join(OUT, "ojos_base.png"))
for src, name in (("Belt", "cinto"), ("Bracers_Armor", "brazales"), ("Shoulder_Armor", "hombrera")):
    grey(lum(os.path.join(SRC, src + ".png")), GEAR_CONTRAST, GEAR_MEAN).save(os.path.join(OUT, name + "_base.png"))
    shutil.copyfile(os.path.join(SRC, src + "_Normals.png"), os.path.join(OUT, name + "_nor.png"))
print("written", sorted(os.listdir(OUT)))
