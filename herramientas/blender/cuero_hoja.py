"""Stitches cuero_ligero's tiles into one sheet (system Python with Pillow, no Blender).

    python cuero_hoja.py <out.jpg> <tag,tag,...> <tile,tile,...> [height]      one row per tag (f1c, f7r...)
    python cuero_hoja.py recortar <out.jpg> <tile.png,tile.png,...> [height]    tiles cropped to the figure, side by side
"""
import os
import sys

from PIL import Image, ImageChops

WHOLE = dict(frente=(0.30, 0.70), espalda=(0.30, 0.70), tc=(0.30, 0.70), paso=(0.22, 0.78), guardia=(0.20, 0.72),
             gorda=(0.30, 0.70))
TILES = os.path.join(os.path.dirname(os.path.abspath(__file__)), "salida", "Armaduras", "_tiles_cuero_ligero")


def main(out, tags, names, h=420):
    def tile(t, n):
        im = Image.open(os.path.join(TILES, "%s_%s.png" % (t, n))).convert("RGB")
        if n in WHOLE:      # the figure stands in the middle third of a whole-body tile
            im = im.crop((int(im.width * WHOLE[n][0]), 0, int(im.width * WHOLE[n][1]), im.height))
        return im
    rows = [[tile(t, n) for n in names.split(",")] for t in tags.split(",")]
    rows = [[im.resize((im.width * int(h) // im.height, int(h))) for im in row] for row in rows]
    sheet = Image.new("RGB", (max(sum(im.width for im in row) for row in rows), int(h) * len(rows)), (184, 190, 200))
    for j, row in enumerate(rows):
        x = 0
        for im in row:
            sheet.paste(im, (x, j * int(h)))
            x += im.width
    sheet.save(out, quality=88)
    print(out, sheet.size)


def crop(out, tiles, h=1600, pad=0.03):
    """Each tile cropped to what differs from its backdrop (top left pixel), all at height h, side by side."""
    ims = []
    for t in tiles.split(","):
        im = Image.open(t if os.path.exists(t) else os.path.join(TILES, t)).convert("RGB")
        box = ImageChops.difference(im, Image.new("RGB", im.size, im.getpixel((2, 2)))).point(lambda v: 255 if v > 10 else 0).getbbox()
        p = int(im.width * pad)
        im = im.crop((max(box[0] - p, 0), 0, min(box[2] + p, im.width), im.height))
        ims.append(im.resize((im.width * int(h) // im.height, int(h)), Image.LANCZOS))
    sheet = Image.new("RGB", (sum(im.width for im in ims), int(h)), ims[0].getpixel((2, 2)))
    x = 0
    for im in ims:
        sheet.paste(im, (x, 0))
        x += im.width
    os.makedirs(os.path.dirname(os.path.abspath(out)), exist_ok=True)
    sheet.save(out, quality=90)
    print(out, sheet.size)


if __name__ == "__main__":
    crop(*sys.argv[2:]) if sys.argv[1] == "recortar" else main(*sys.argv[1:])
