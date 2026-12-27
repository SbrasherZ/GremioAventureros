"""Maps of the two looks offered to the author. System Python with numpy and opencv.
A_*: the 2K scans with their photo noise taken out (edges kept) and flatter relief.  B_*: painted from scratch, tileable, 2048 px.
"""
import os
import numpy as np, cv2
H = os.path.dirname(os.path.abspath(__file__)); R = os.path.normpath(os.path.join(H, "..", "..", "..", "Juego", "Assets", "Resources")); OUT = os.path.join(H, "texturas")
SCANS = ["rough_wood", "plastered_wall", "large_floor_tiles_02", "dirt_floor", "brown_leather", "rough_linen", "hessian_230"]
N = 2048


def scan(n):
    if n:
        d = os.path.join(R, "Terceros", "Edificios", n); im = cv2.resize(cv2.imread(os.path.join(d, n + "_base.jpg")), (N, N), interpolation=cv2.INTER_AREA); P = 64
        im = cv2.copyMakeBorder(im, P, P, P, P, cv2.BORDER_WRAP)
        for _ in range(3): im = cv2.bilateralFilter(im, 11, 34, 9)
        im = cv2.edgePreservingFilter(im, flags=1, sigma_s=22, sigma_r=.28)[P:-P, P:-P].astype(np.float32); low = cv2.GaussianBlur(np.tile(im, (1, 1, 1)), (0, 0), 90, borderType=cv2.BORDER_REPLICATE); mean = im.mean((0, 1))
        im = mean + (im - low) * .80 + (low - mean) * .35  # big stains and contrast down, so one plank reads as one colour
        cv2.imwrite(os.path.join(OUT, f"A_{n}.jpg"), np.clip(im, 0, 255).astype(np.uint8), [1, 93])
        nm = cv2.resize(cv2.imread(os.path.join(d, n + "_nor.jpg")), (N, N), interpolation=cv2.INTER_AREA); cv2.imwrite(os.path.join(OUT, f"A_{n}_nor.jpg"), cv2.GaussianBlur(nm, (0, 0), 2.2), [1, 93])


def cloud(seed, fu, fv, soft=.5):
    """Tileable noise, 0-1 spread: fu and fv waves across the map along u (x) and v (y)."""
    r = np.random.default_rng(seed); X = np.fft.fft2(r.standard_normal((N, N))); y, x = np.fft.fftfreq(N) * N, np.fft.fftfreq(N) * N; q = np.sqrt((x[None] / fu) ** 2 + (y[:, None] / fv) ** 2)
    a = np.fft.ifft2(X * np.exp(-((q - .7) / soft) ** 2)).real.astype(np.float32); a = (a - a.mean()) / a.std(); return np.clip(.5 + a * .22, 0, 1)
step = lambda a, b, x: (lambda t: t * t * (3 - 2 * t))(np.clip((x - a) / (b - a), 0, 1))
mix = lambda a, b, t: a + (np.asarray(b, np.float32) - a) * t[..., None]
def save(name, im): cv2.imwrite(os.path.join(OUT, f"B_{name}.jpg"), np.clip(im[..., ::-1] * 255, 0, 255).astype(np.uint8), [1, 94])


def wood():
    """Long, nearly straight grain in few soft tones, with drawn veins that swell and break, and a knot here and there."""
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N; warp = (cloud(3, .9, 2.4) - .5) * 1.5 + (cloud(6, 2.5, 6) - .5) * .45
    for kx, ky, s in ((.27, .31, .040), (.73, .78, .030)):  # veins open round the knots
        dx, dy = (x - kx + .5) % 1 - .5, (y - ky + .5) % 1 - .5; warp += np.sign(dy) * 1.25 * np.exp(-(dx / (s * 3.4)) ** 2 - (np.abs(dy) / (s * 1.7))) * step(0, .008, np.abs(dy))
    ph = y * 13 + warp; saw = ph % 1; tone = np.sin(np.floor(ph) % 13 * 2.4) * .5 + .5
    im = np.ones((N, N, 3), np.float32) * np.float32([.76, .72, .69]); im = mix(im, [.84, .81, .76], step(.35, .85, tone) * .7); im = mix(im, [.67, .61, .61], step(.65, .15, tone) * .55)
    im = mix(im, [.92, .90, .84], step(.45, .92, saw) * step(1.0, .95, saw) * .5); im = mix(im, [.62, .55, .57], step(.45, .03, saw) * .40)  # each vein: shade under it, light over it
    w = .02 + .055 * step(.40, .80, cloud(11, 3, 9)); line = step(w, w * .3, np.minimum(saw, 1 - saw)) * step(.26, .46, cloud(12, 4, 11)); im = mix(im, [.43, .34, .37], line * .72)
    im = mix(im, [.58, .50, .52], step(.70, .80, cloud(21, 5, 110, .35)) * .35); im = mix(im, [.97, .95, .89], step(.72, .82, cloud(22, 4, 100, .35)) * .25)
    for kx, ky, s in ((.27, .31, .040), (.73, .78, .030)):
        dx, dy = ((x - kx + .5) % 1 - .5) / 1.7, (y - ky + .5) % 1 - .5; r = np.sqrt(dx * dx + dy * dy) / s * (1 + .25 * (cloud(24, 20, 20) - .5)); im = mix(im, [.56, .47, .49], step(1.0, .75, r) * .75); im = mix(im, [.38, .29, .33], step(.50, .32, r) * .7)
    im *= (.975 + .05 * cloud(31, 3, 170, .4))[..., None]; save("madera", im)


def stone():
    """Broad diagonal brushwork, cool in the low spots and warm where it is worn, with a few chips."""
    f = cloud(41, 3, 3) * .55 + cloud(42, 9, 5) * .30 + cloud(43, 26, 9) * .15; im = np.ones((N, N, 3), np.float32) * np.float32([.74, .73, .72]); im = mix(im, [.64, .63, .67], step(.53, .38, f) * .7); im = mix(im, [.84, .82, .78], step(.49, .62, f) * .7)
    b = cloud(48, 34, 11, .35); im = mix(im, [.90, .88, .83], step(.62, .74, b) * .35); im = mix(im, [.58, .56, .62], step(.38, .26, b) * .30); c = cloud(44, 4, 4); im = mix(im, [.45, .42, .49], step(.008, .002, np.abs(c - .5)) * step(.60, .68, cloud(45, 5, 5)) * .7)
    im *= (.98 + .04 * cloud(47, 80, 30, .4))[..., None]; save("piedra", im)


def plaster():
    f = cloud(51, 3, 2.5) * .7 + cloud(52, 10, 6) * .3; im = np.ones((N, N, 3), np.float32) * np.float32([.87, .855, .835]); im = mix(im, [.825, .805, .805], step(.52, .36, f) * .7); im = mix(im, [.92, .905, .875], step(.48, .64, f) * .8)
    b = cloud(53, 20, 9, .35); im = mix(im, [.95, .935, .90], step(.60, .74, b) * .30); im = mix(im, [.79, .765, .775], step(.40, .26, b) * .25); im *= (.99 + .02 * cloud(55, 70, 24, .4))[..., None]; save("revoque", im)


def leather():
    f = cloud(61, 6, 6) * .6 + cloud(62, 18, 18) * .4; im = np.ones((N, N, 3), np.float32) * np.float32([.72, .69, .68]); im = mix(im, [.63, .58, .61], step(.52, .36, f) * .7); im = mix(im, [.82, .79, .75], step(.49, .64, f) * .6); im = mix(im, [.52, .45, .50], step(.008, .002, np.abs(cloud(63, 16, 16) - .5)) * step(.5, .62, cloud(64, 5, 5)) * .4); save("cuero", im)


def cloth():
    y, x = np.mgrid[0:N, 0:N].astype(np.float32) / N; k = 48; w = np.sin(x * k * 6.2832) * np.sin(y * k * 6.2832); im = np.ones((N, N, 3), np.float32) * np.float32([.80, .785, .77]); im = mix(im, [.70, .67, .70], step(.10, -.45, w) * .45); im = mix(im, [.90, .885, .85], step(.25, .7, w) * .45); im *= (.95 + .10 * cloud(71, 8, 8))[..., None]; save("tela", im)


def metal(): im = np.ones((N, N, 3), np.float32) * np.float32([.78, .78, .79]); f = cloud(81, 7, 20); im = mix(im, [.66, .65, .70], step(.47, .40, f) * .6); im = mix(im, [.92, .92, .90], step(.57, .64, f) * .6); save("metal", im)


if __name__ == "__main__":
    import sys
    from concurrent.futures import ThreadPoolExecutor
    with ThreadPoolExecutor(4) as ex:
        for q in [ex.submit(f) for f in (wood, stone, plaster, leather, cloth, metal)] + ([ex.submit(scan, n) for n in SCANS] if "solo_b" not in sys.argv else []): q.result()
    ns = ["A_rough_wood", "A_plastered_wall", "A_large_floor_tiles_02", "A_brown_leather", "B_madera", "B_revoque", "B_piedra", "B_cuero"]; q = [cv2.resize(cv2.imread(os.path.join(OUT, n + ".jpg")), (500, 500), interpolation=cv2.INTER_AREA) for n in ns]
    cv2.imwrite(os.path.join(H, "salida", "texturas_estilo.jpg"), np.vstack([np.hstack(q[:4]), np.hstack(q[4:])]))
