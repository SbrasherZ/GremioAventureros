"""Synthesises the water sounds no downloaded pack has: small splashes and a fishing reel's ratchet.
The river loop is a recording now (sonido_armar.py, amb_river); river() stays as a fallback.

Procedural (filtered noise plus resonant bubbles), so no licence to track. Writes Ogg Vorbis into Resources/Sonido/
with the same names GameAudio expects (<key>_<n>.ogg). Run from the repository root:

    uv run --no-project --with soundfile --with numpy --with scipy python -I herramientas/sonido_agua.py
"""
import os
import numpy as np
import soundfile as sf
from scipy.signal import butter, sosfilt

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
OUT = os.path.join(ROOT, "Juego", "Assets", "Resources", "Sonido")
RATE = 44100
rng = np.random.default_rng(4471)


def band(x, lo=None, hi=None, order=2):
    if lo and hi:
        sos = butter(order, [lo, hi], "bandpass", fs=RATE, output="sos")
    elif lo:
        sos = butter(order, lo, "highpass", fs=RATE, output="sos")
    else:
        sos = butter(order, hi, "lowpass", fs=RATE, output="sos")
    return sosfilt(sos, x).astype("float32")


def bubble(f0, tau, amp, rise=1.6):
    """A water bubble: a sine whose pitch rises as it decays (Minnaert resonance)."""
    n = int(tau * 6 * RATE)
    t = np.arange(n) / RATE
    f = f0 * (1 + rise * t / (tau * 6))
    phase = 2 * np.pi * np.cumsum(f) / RATE
    env = np.exp(-t / tau) * np.minimum(1, t / 0.002)
    return (np.sin(phase) * env * amp).astype("float32")


def scatter(n_samples, rate_per_s, fmin, fmax, tmin, tmax, amin, amax):
    out = np.zeros(n_samples, "float32")
    count = int(rate_per_s * n_samples / RATE)
    for _ in range(count):
        b = bubble(np.exp(rng.uniform(np.log(fmin), np.log(fmax))), rng.uniform(tmin, tmax), rng.uniform(amin, amax))
        s = rng.integers(0, max(1, n_samples - len(b)))
        out[s:s + len(b)] += b[: n_samples - s]
    return out


def slow_wobble(n, freq, depth):
    t = np.arange(n) / RATE
    w = np.zeros(n, "float32")
    for k in range(3):
        w += np.sin(2 * np.pi * freq * (k + 1) * 0.73 * t + rng.uniform(0, 6.28)).astype("float32") / (k + 1)
    return 1 + depth * w / 1.8


def seamless(x, seconds=1.5):
    f = int(seconds * RATE)
    up = np.sqrt(np.linspace(0, 1, f, dtype="float32"))[:, None]
    out = x[:-f].copy()
    out[:f] = x[:f] * up + x[-f:] * up[::-1]
    return out


def level(x, rms):
    x = x * (rms / max(1e-9, float(np.sqrt((x ** 2).mean()))))
    peak = float(np.abs(x).max())
    return x * (0.95 / peak) if peak > 0.95 else x


def river(seconds=26.0):
    n = int(seconds * RATE)
    chans = []
    shared = rng.standard_normal(n).astype("float32")
    for c in range(2):
        noise = 0.6 * shared + 0.8 * rng.standard_normal(n).astype("float32")
        rumble = band(noise, hi=500) * slow_wobble(n, 0.11, 0.25) * 1.2
        rush = band(noise, lo=700, hi=3500, order=4) * slow_wobble(n, 0.37, 0.45) * 0.16
        babble = band(rng.standard_normal(n).astype("float32"), lo=1500, hi=3500, order=4) * 0.1
        babble *= np.clip(band(rng.standard_normal(n).astype("float32"), hi=14) * 9, 0, None)  # gurgles come and go
        bubbles = scatter(n, 55, 350, 1600, 0.006, 0.03, 0.05, 0.22)
        bubbles += scatter(n, 8, 180, 420, 0.02, 0.06, 0.08, 0.2)  # a few deeper glugs
        chans.append(band(rumble + rush + babble + bubbles, hi=6000, order=4))  # no hiss: a river is mostly low and mid
    x = np.stack(chans, axis=1)
    return level(seamless(x), 0.07)


def splash(seed_size):
    """A float or a fish breaking the surface: a short noisy slap, a plop and a scatter of small bubbles after."""
    n = int(0.9 * RATE)
    t = np.arange(n) / RATE
    slap = band(rng.standard_normal(n).astype("float32"), lo=700, hi=7000) * np.exp(-t / (0.035 + 0.04 * seed_size))
    plop = np.zeros(n, "float32")
    b = bubble(rng.uniform(260, 380) / (0.6 + seed_size), 0.025 + 0.02 * seed_size, 0.9, rise=2.5)
    plop[: len(b)] += b
    tail = scatter(n, 30 + 40 * seed_size, 500, 2200, 0.004, 0.018, 0.05, 0.25)
    tail *= np.exp(-t / 0.25).astype("float32")
    x = slap * (0.6 + 0.6 * seed_size) + plop + tail
    x = x * np.minimum(1, t / 0.003).astype("float32")
    return (x * (0.89 / float(np.abs(x).max())))[:, None]


def reel(seconds, clicks_per_s):
    """A reel's ratchet: a train of tiny metallic clicks with a little jitter."""
    n = int(seconds * RATE)
    x = np.zeros(n, "float32")
    gap = RATE / clicks_per_s
    pos = 0.0
    click_n = int(0.012 * RATE)
    ct = np.arange(click_n) / RATE
    while pos < n - click_n:
        tick = band(rng.standard_normal(click_n).astype("float32"), lo=2500, hi=8000) * np.exp(-ct / 0.0015)
        ring = np.sin(2 * np.pi * rng.uniform(2100, 2400) * ct).astype("float32") * np.exp(-ct / 0.004) * 0.35
        s = int(pos)
        x[s:s + click_n] += (tick + ring) * rng.uniform(0.7, 1.0)
        pos += gap * rng.uniform(0.85, 1.15)
    t = np.arange(n) / RATE
    x *= np.minimum(1, np.minimum(t / 0.01, (seconds - t) / 0.05)).astype("float32")
    return (x * (0.8 / float(np.abs(x).max())))[:, None]


def write(folder, key, i, x):
    path = os.path.join(OUT, folder, f"{key}_{i}.ogg")
    with sf.SoundFile(path, "w", RATE, x.shape[1], format="OGG", subtype="VORBIS") as f:
        for k in range(0, len(x), RATE * 5):
            f.write(x[k:k + RATE * 5])
    print(path, f"{len(x) / RATE:.2f}s")


if __name__ == "__main__":
    for i, size in enumerate((0.2, 0.5, 0.9), 1):
        write("mundo", "splash", i, splash(size))
    write("mundo", "reel", 1, reel(0.7, 22))
    write("mundo", "reel", 2, reel(0.7, 26))
