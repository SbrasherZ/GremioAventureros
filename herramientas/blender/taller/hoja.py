"""Contact sheet of the pieces library: python taller/hoja.py [px]  (system Python with Pillow; no Blender).
Rows = piece x sex, columns = the tiles taller_prueba rendered (frente, atras, paso, sentada, guardia, b100) -> salida/taller/comunes.png
and one comunes_<family>.png each. Family names come from comunes.FAMILIAS, repeated here to run without bpy."""
import glob
import os
import sys

from PIL import Image, ImageDraw

OUT = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "salida", "taller")
FAMILIAS = dict(ribete=("ribete_falda", "ribete_cana"), cinto=("cinto",), botas_rodillera=("botas_rodillera",), emblema=("emblema",),
                colgante=tuple("colgante_" + k for k in ("libro", "farol", "incensario", "bolsa", "estuche")))
TELA = dict(falda=("falda_tunica", "falda_tunica_corta", "falda_tunica_cerrada", "falda_tunica_corta_cerrada", "falda_plisada",
                   "falda_plisada_larga"),
            estola=("estola",), muceta=("muceta",), manga=("manga", "manga_campana"), tabardo=("tabardo", "tabardo_knee"))   # tela.FAMILIAS
PLACAS = dict(placas=("peto", "hombreras", "codera", "brazal", "guantelete", "faldar", "rodillera", "grebas", "yelmo"))   # placas.FAMILIAS
CUERO = dict(jubon=("jubon", "jubon_corse", "jubon_top", "jubon_chaleco"), oso=("peto_cuero_oso", "faldon_tiras"),
             brazos=("brazales_cuero", "hombrera_cuero"), piernas=("short_cuero", "botas_cuero", "botas_cuero_altas", "botas_cuero_rodilla"))     # cuero.FAMILIAS (less the umbrella `cuero`)
LABEL_H = 16


def sheet(names, px, path):
    rows = [(n, s) for n in names for s in "fm" if glob.glob(os.path.join(OUT, "tiles", "%s_%s_*.png" % (n, s)))]
    if not rows:
        return
    cols = max(len(glob.glob(os.path.join(OUT, "tiles", "%s_%s_*.png" % r))) for r in rows)
    img = Image.new("RGB", (cols * px, len(rows) * (px + LABEL_H)), (40, 40, 40))
    d = ImageDraw.Draw(img)
    for i, (n, s) in enumerate(rows):
        y = i * (px + LABEL_H)
        d.text((4, y + 2), "%s %s" % (n, s), fill=(255, 255, 255))
        for j, f in enumerate(sorted(glob.glob(os.path.join(OUT, "tiles", "%s_%s_*.png" % (n, s))))):
            img.paste(Image.open(f).convert("RGB").resize((px, px)), (j * px, y + LABEL_H))
    img.save(path)


if __name__ == "__main__":
    px = int(sys.argv[1]) if len(sys.argv) > 1 else 200
    for module, familias in (("comunes", FAMILIAS), ("tela", TELA), ("placas", PLACAS), ("cuero", CUERO)):
        sheet([n for f in familias.values() for n in f], px, os.path.join(OUT, "%s.png" % module))
        for fam, names in familias.items():
            sheet(names, px, os.path.join(OUT, "%s_%s.png" % (module, fam)))
