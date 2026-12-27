"""Maps for the lower graphics.   python texturas_calidad.py
media/: base and relief at 1024 (only for the previews here: in the game its own texture option drops a mip).
baja/: base at 512 with the relief's light and shade painted in, so that the shader needs no normal map and the surface looks the same."""
import os, numpy as np
from PIL import Image
HERE = os.path.dirname(os.path.abspath(__file__)); OWN = os.path.join(HERE, "texturas"); STEEL = os.path.normpath(os.path.join(HERE, "..", "..", "..", "Juego", "Assets", "Resources", "Armaduras", "texturas"))
L = np.array((-.42, .55, .72)); L /= np.linalg.norm(L); jobs = []
for f in sorted(os.listdir(OWN)):
    if f.startswith("A_") and not f.endswith("_nor.jpg"): jobs.append((os.path.join(OWN, f), os.path.join(OWN, f[:-4] + "_nor.jpg")))
    elif f.endswith(".png"): jobs.append((os.path.join(OWN, f), None))
for n in ("acero", "acero_borde"): jobs.append((os.path.join(STEEL, n + "_base.png"), os.path.join(STEEL, n + "_nor.png")))
name = lambda p: os.path.splitext(os.path.basename(p))[0] + ".jpg"
for d in ("media", "baja"): os.makedirs(os.path.join(OWN, d), exist_ok=True)
for base, nor in jobs:
    b = Image.open(base).convert("RGB"); half = lambda im, k: im.resize((max(4, im.width // k), max(4, im.height // k)), Image.LANCZOS); half(b, 2).save(os.path.join(OWN, "media", name(base)), quality=92)
    if nor:
        n = Image.open(nor).convert("RGB"); half(n, 2).save(os.path.join(OWN, "media", name(nor)), quality=92); v = np.asarray(half(n, 2), float) / 127.5 - 1; v /= np.linalg.norm(v, axis=2, keepdims=True) + 1e-6
        k = (v @ L) / L[2]; k = 1 + (k / k.mean() - 1) * .75; a = np.asarray(half(b, 2), float) / 255; a = np.clip(a ** 2.2 * k[..., None], 0, 1) ** (1 / 2.2); b = Image.fromarray((a * 255).astype("uint8")); small = half(b, 2)
    else: small = half(b, 2)   # drawings (map, notices, arms) stay legible
    small.save(os.path.join(OWN, "baja", name(base)), quality=92)
print(len(jobs), {d: sum(os.path.getsize(os.path.join(OWN, d, f)) for f in os.listdir(os.path.join(OWN, d))) // 1024 for d in ("media", "baja")}, "KB")
