"""Builds the game's sound set from the downloaded packs (CC0, plus CC-BY ones credited in Terceros/LEEME.md).

Reads herramientas/blender/descargas/sonido/<pack>/ (originals, outside git; see Juego/Assets/Terceros/LEEME.md) and writes
Ogg Vorbis files named <key>_<n>.ogg under Resources/Sonido/. Effects go mono, trimmed and peak-normalised; music and
ambience stay stereo and are levelled by RMS. Run from the repository root:

    uv run --no-project --with soundfile --with numpy --with scipy python -I herramientas/sonido_armar.py [out_dir [key ...]]

out_dir defaults to the staging copy (herramientas/blender/descargas/sonido_staging/Juego/Assets/Resources/Sonido).
"""
import glob, os, sys
import numpy as np
import soundfile as sf
from scipy.signal import resample_poly

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "herramientas", "blender", "descargas", "sonido")
OUT = sys.argv[1] if len(sys.argv) > 1 else os.path.join(
    ROOT, "herramientas", "blender", "descargas", "sonido_staging", "Juego", "Assets", "Resources", "Sonido")
RATE = 44100

WT = "medicinestorm_weapon_textures/**/"
RPG = "artisticdude_rpg_sound_pack/**/"
KRPG = "kenney_rpg_audio/**/"
KUI = "kenney_interface_sounds/**/"
KJ = "kenney_music_jingles/**/"
R80 = "rubberduck_80_rpg_sfx/**/"
R100 = "rubberduck_100_metal_wood/**/"
ARC = "jaggedstone_magic_spell/"

# key: (folder, kind, [source globs relative to SRC], options)
# kind: "sfx" (mono, trimmed, peak 0.89), "loop" (stereo, RMS-levelled, seam cross-faded), "music" (stereo, RMS-levelled)
# options: split=n  cut a multi-take file on silence and keep the first n takes
#          gap=s    the silence that separates two takes (0.25 s unless given)
#          thresh=f the share of the peak that counts as sound when cutting takes (0.04; higher for noisy recordings)
#          max=s    longest length in seconds (faded out)
#          fade     fade the ends of a piece that was not cut to loop
#          take=n   only the first n files of the glob
M = {
    # ---- music ----
    "music_guild":  ("musica", "music", ["randommind_old_tower_inn/Loop_The_Old_Tower_Inn.wav"], {}),
    "music_town":   ("musica", "music", ["randommind_market_day/Loop_Market_Day.wav"], {}),
    "music_night":  ("musica", "music", ["randommind_rising_moon/Rising_Moon_0.mp3"], {"fade": True}),
    "music_cave":   ("musica", "music", ["wortmann_dark_cavern/dark_cavern_ambient_002.ogg"], {}),
    "music_forest": ("musica", "music", ["randommind_exploration/Exploration.wav"], {"fade": True}),
    "music_crypt":  ("musica", "music", ["kindland_forgotten_tomb/Forgoten_tombs_1.mp3"], {"fade": True}),
    "music_combat": ("musica", "music", ["randommind_battle/battle_1.wav"], {"fade": True}),
    "music_boss":   ("musica", "music", ["emma_ma_determined_pursuit/determined_pursuit_loop.wav"], {}),
    # ---- ambience ----
    "amb_tavern": ("ambiente", "loop", ["bobjt_crowded_pub/crowded_pub_2025_1.ogg"], {}),
    "amb_fire":   ("ambiente", "loop", ["pagdev_fireplace/fire.wav"], {}),
    "amb_wind":   ("ambiente", "loop", ["bashar3a_wind/wind background noise 2.wav"], {}),
    "amb_birds":  ("ambiente", "loop", ["isaiah658_birds/birds-isaiah658_0.ogg"], {}),
    "amb_cave":   ("ambiente", "loop", ["qubodup_dripping/atmosbasement.mp3_.flac"], {}),
    "amb_river":  ("ambiente", "loop", ["kurt_stream/stream-waterfall/stream1.ogg"], {}),  # CC-BY 3.0, credited
    # ---- combat: swings ----
    "swing":        ("combate", "sfx", ["artisticdude_swishes/**/swish-%d.wav" % i for i in (3, 4, 7, 8, 9)], {}),
    "swing_sword":  ("combate", "sfx", ["starninjas_swords/**/sword.%d.ogg" % i for i in (3, 4, 6, 7)], {}),
    "swing_blade":  ("combate", "sfx", [WT + "Katana Swing.wav", WT + "Sabre Swing.wav"], {"split": 2, "max": 1.0}),
    "swing_dagger": ("combate", "sfx", [WT + "Dagger Swing.wav", WT + "Seax Swing.wav"], {"split": 2, "max": 1.0}),
    "swing_axe":    ("combate", "sfx", [WT + "Axe Swing.wav"], {"split": 4, "max": 1.0}),
    "swing_spear":  ("combate", "sfx", [WT + "Spear Swing.wav"], {"split": 4, "max": 1.0, "thresh": 0.25}),
    "swing_heavy":  ("combate", "sfx", [RPG + "swing.wav", RPG + "swing2.wav", RPG + "swing3.wav"], {}),
    # ---- combat: hits ----
    "hit_flesh":  ("combate", "sfx", ["qubodup_punch/**/qubodupPunch0%d.flac" % i for i in range(1, 6)], {}),
    "hit_armour": ("combate", "sfx", [R100 + "metal_hit_0%d.ogg" % i for i in range(1, 6)], {"max": 1.2}),
    "hit_slime":  ("combate", "sfx", [R80 + "creature_slime_0%d.ogg" % i for i in range(1, 5)], {"max": 1.2}),
    "block":      ("combate", "sfx", ["starninjas_shield_blocks/**/impact.%d.ogg" % i for i in (1, 3, 6, 8, 9)], {}),
    "parry":      ("combate", "sfx", ["starninjas_swords/**/sword_clash.%d.ogg" % i for i in (2, 3, 5, 10)], {}),
    "hurt":       ("combate", "sfx", ["haeldb_yelling/**/3grunt%d.wav" % i for i in range(1, 5)], {"max": 1.2}),
    "shout":      ("combate", "sfx", ["haeldb_yelling/**/yell%d.wav" % i for i in (1, 2, 3)], {"max": 2.0}),
    # ---- combat: bows ----
    "bow_draw":         ("combate", "sfx", [WT + "English Longbow Draw.wav", WT + "Scythian Recurve Draw.wav"], {"split": 2, "max": 1.6}),
    "bow_release":      ("combate", "sfx", [WT + "English Longbow Shoot.wav", WT + "Scythian Recurve Shoot.wav"], {"split": 2, "max": 1.2}),
    "crossbow_release": ("combate", "sfx", [WT + "Crossbow Shoot.wav"], {"split": 3, "max": 1.2}),
    "arrow_hit":        ("combate", "sfx", [R100 + "wood_hit_0%d.ogg" % i for i in (1, 2, 3, 4)], {"max": 0.8}),
    # ---- spells ----
    "cast_fire":        ("magia", "sfx", [R80 + "spell_fire_0%d.ogg" % i for i in (1, 2, 3)], {"max": 2.0}),
    "impact_fire":      ("magia", "sfx", ["legit_audio_fire_staff/**/LEGIT_FIR_Fire_Staff %d-Audio.wav" % i for i in (1, 2, 3, 4)], {"max": 2.0}),
    "cast_ice":         ("magia", "sfx", ["bart_ice_spells/**/coldsnap.wav", "artisticdude_freeze/freeze.wav"], {"max": 2.2}),
    "impact_ice":       ("magia", "sfx", ["bart_ice_spells/**/ice.wav"], {}),
    "cast_lightning":   ("magia", "sfx", ["timopy_misc_sfx/**/ElectricSpark.ogg", "faxcorp_electricity/powerup.wav"], {"max": 1.8}),
    "impact_lightning": ("magia", "sfx", ["timopy_misc_sfx/**/LightningStrike.ogg", "faxcorp_electricity/hit.wav", "faxcorp_electricity/shieldhit.wav"], {"max": 2.2}),
    "cast_dark":        ("magia", "sfx", ["qubodup_dark_magic/**/fout-02.flac"], {}),
    "impact_dark":      ("magia", "sfx", ["qubodup_dark_magic/**/fout-01.flac", "qubodup_dark_magic/**/fout-03.flac"], {"max": 2.5}),
    "cast_light":       ("magia", "sfx", ["timopy_misc_sfx/**/HolyAa.ogg", ARC + "magical_4.ogg"], {"max": 2.0}),
    "impact_light":     ("magia", "sfx", [ARC + "magical_3.ogg", ARC + "magical_1_0.ogg"], {"max": 1.8}),
    "cast_mana":        ("magia", "sfx", [RPG + "magic1.wav", RPG + "spell.wav", R80 + "spell_01.ogg", R80 + "spell_02.ogg"], {"max": 1.8}),
    "impact_mana":      ("magia", "sfx", [ARC + "magical_2.ogg", ARC + "magical_5.ogg", ARC + "magical_7_0.ogg"], {"max": 1.6}),
    "heal":             ("magia", "sfx", ["someoneman_cure_magic/**/Cure%d.wav" % i for i in (1, 3, 5)], {}),
    "buff":             ("magia", "sfx", ["someoneman_cure_magic/**/Cure%d.wav" % i for i in (2, 4, 8)], {}),
    # ---- footsteps ----
    "step_wood":  ("pasos", "sfx", ["tinyworlds_different_steps/**/wood0%d.ogg" % i for i in (1, 2, 3)], {}),
    "step_stone": ("pasos", "sfx", ["qubodup_fantozzi_footsteps/**/Fantozzi-Stone%s.flac" % s for s in ("L1", "R1", "L2", "R2", "L3", "R3")], {"max": 0.6}),
    "step_dirt":  ("pasos", "sfx", ["qubodup_fantozzi_footsteps/**/Fantozzi-Sand%s.flac" % s for s in ("L1", "R1", "L2", "R2", "L3", "R3")], {"max": 0.6}),
    "step_grass": ("pasos", "sfx", ["tinyworlds_different_steps/**/leaves01.ogg", "tinyworlds_different_steps/**/leaves02.ogg",
                                    KRPG + "footstep00.ogg", KRPG + "footstep01.ogg", KRPG + "footstep02.ogg"], {"max": 0.6}),
    # ---- interface ----
    "ui_click":       ("ui", "sfx", [KUI + "click_00%d.ogg" % i for i in (1, 2, 3)], {}),
    "ui_open":        ("ui", "sfx", [KUI + "open_001.ogg", KUI + "open_002.ogg"], {}),
    "ui_close":       ("ui", "sfx", [KUI + "close_001.ogg", KUI + "close_002.ogg"], {}),
    "ui_error":       ("ui", "sfx", [KUI + "error_004.ogg", KUI + "error_006.ogg"], {}),
    "coins":          ("ui", "sfx", [KRPG + "handleCoins.ogg", KRPG + "handleCoins2.ogg", RPG + "coin.wav", RPG + "coin2.wav"], {"max": 1.2}),
    "level_up":       ("ui", "sfx", [KJ + "jingles_STEEL02.ogg"], {"max": 3}),
    "quest_accept":   ("ui", "sfx", [KJ + "jingles_PIZZA04.ogg", KJ + "jingles_PIZZA16.ogg"], {"max": 3}),
    "quest_complete": ("ui", "sfx", [KJ + "jingles_STEEL12.ogg"], {"max": 3}),
    "group_return":   ("ui", "sfx", [KJ + "jingles_STEEL10.ogg", KJ + "jingles_PIZZA10.ogg"], {"max": 3}),
    # ---- world ----
    "door_open":  ("mundo", "sfx", [KRPG + "doorOpen_1.ogg", KRPG + "doorOpen_2.ogg", "qubodup_door_set/**/qubodup-DoorOpen01.flac"], {"max": 2.0}),
    "door_close": ("mundo", "sfx", [KRPG + "doorClose_1.ogg", KRPG + "doorClose_2.ogg", "qubodup_door_set/**/qubodup-DoorClose01.flac"], {"max": 2.0}),
    "chest":      ("mundo", "sfx", ["oiboo_open_chest/open chest_0.wav"], {}),
    "pickup":     ("mundo", "sfx", [KRPG + "handleSmallLeather.ogg", KRPG + "handleSmallLeather2.ogg", KRPG + "cloth1.ogg"], {"max": 1.0}),
    "mining":     ("mundo", "sfx", ["jordan4ibanez_mining/mining_1.ogg"], {"split": 5, "max": 0.8, "gap": 0.06}),
    "wood_chop":  ("mundo", "sfx", [KRPG + "chop.ogg", R100 + "wood_hit_05.ogg", R100 + "wood_hit_07.ogg"], {"max": 1.0}),
    "drink":      ("mundo", "sfx", ["qubodup_bottle_drink/**/swallow-0%d.flac" % i for i in (1, 2, 3)], {"max": 1.5}),
    "eat":        ("mundo", "sfx", ["starninjas_eating/**/*.ogg"], {"max": 1.5, "take": 4}),
}


def load(path):
    x, sr = sf.read(path, always_2d=True, dtype="float32")
    if sr != RATE:
        g = int(np.gcd(sr, RATE))
        x = resample_poly(x, RATE // g, sr // g, axis=0).astype("float32")
    return x


def active(x, thresh):
    """Mask of 10 ms windows where the sound is above the threshold."""
    w = RATE // 100
    env = np.abs(x).max(axis=1)
    n = len(env) // w
    if n == 0:
        return np.zeros(0, bool)
    return env[:n * w].reshape(n, w).max(axis=1) > thresh


def trim(x):
    idx = np.nonzero(active(x, max(0.01, 0.02 * float(np.abs(x).max()))))[0]
    if len(idx) == 0:
        return x
    w = RATE // 100
    return x[max(0, idx[0] * w - w // 2): min(len(x), (idx[-1] + 4) * w)]


def takes(x, n, gap=0.25, thresh=0.04):
    """Cuts a multi-take recording wherever it stays quiet for `gap` seconds and returns the first n takes, tails included."""
    peak = float(np.abs(x).max())
    a, low = active(x, max(0.01, thresh * peak)), active(x, max(0.003, thresh * 0.2 * peak))
    w, gap, out, start, quiet = RATE // 100, max(2, int(gap * 100)), [], None, 0
    for i, on in enumerate(a):
        if on:
            if start is None:
                start = i
            quiet = 0
        elif start is not None:
            quiet += 1
            if quiet >= gap:
                out.append((start, i - quiet + 1))
                start = None
    if start is not None:
        out.append((start, len(a)))
    out = [(s, e) for s, e in out if e - s >= 3]  # drop clicks under 30 ms
    cut = []
    for k, (s, e) in enumerate(out[:n]):
        limit = out[k + 1][0] - 2 if k + 1 < len(out) else len(low)
        while e < limit and low[e]:  # keep the quiet ring-out up to the next take
            e += 1
        cut.append(x[max(0, s * w - w // 2): (e + 2) * w])
    return cut


def fade(x, head, tail):
    x = x.copy()
    h, t = min(int(head * RATE), len(x) // 2), min(int(tail * RATE), len(x) // 2)
    if h:
        x[:h] *= np.linspace(0, 1, h, dtype="float32")[:, None]
    if t:
        x[-t:] *= np.linspace(1, 0, t, dtype="float32")[:, None]
    return x


def seamless(x, seconds=1.0):
    """Blends the tail into the head so the loop has no seam; the result is that much shorter."""
    f = min(int(seconds * RATE), len(x) // 4)
    up = np.sqrt(np.linspace(0, 1, f, dtype="float32"))[:, None]
    out = x[:-f].copy()
    out[:f] = x[:f] * up + x[-f:] * up[::-1]
    return out


def level_rms(x, target):
    rms = float(np.sqrt((x ** 2).mean())) or 1.0
    x = x * (target / rms)
    peak = float(np.abs(x).max())
    return x * (0.95 / peak) if peak > 0.95 else x


def write(path, x):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    with sf.SoundFile(path, "w", RATE, x.shape[1], format="OGG", subtype="VORBIS") as f:
        for i in range(0, len(x), RATE * 5):  # libsndfile's Vorbis writer overflows its stack on one large block
            f.write(x[i:i + RATE * 5])


def build():
    total, missing = 0, []
    only = sys.argv[2:]  # optional keys: rebuild just these
    for key, (folder, kind, globs, opt) in M.items():
        if only and key not in only:
            continue
        files = []
        for g in globs:
            hit = sorted(glob.glob(os.path.join(SRC, g), recursive=True))
            if not hit:
                missing.append(f"{key}: {g}")
            files += hit
        if "take" in opt:
            files = files[:opt["take"]]
        clips = []
        for f in files:
            x = load(f)
            if kind == "sfx":
                x = x.mean(axis=1, keepdims=True)
                for p in (takes(x, opt["split"], opt.get("gap", 0.25), opt.get("thresh", 0.04)) if "split" in opt else [trim(x)]):
                    if len(p) < RATE // 200:
                        continue
                    if "max" in opt and len(p) > opt["max"] * RATE:
                        p = fade(p[:int(opt["max"] * RATE)], 0, 0.15)
                    p = fade(p, 0.002, 0.01)
                    clips.append(p * (0.89 / max(1e-6, float(np.abs(p).max()))))
            elif kind == "loop":
                clips.append(level_rms(seamless(trim(x)), 0.07))
            else:
                if opt.get("fade"):
                    x = fade(trim(x), 0.3, 2.5)
                clips.append(level_rms(x, 0.11))
        for i, c in enumerate(clips, 1):
            path = os.path.join(OUT, folder, f"{key}_{i}.ogg")
            write(path, c)
            total += os.path.getsize(path)
        print(f"{key:18s} {len(clips)} clip(s) " + " ".join(f"{len(c) / RATE:.2f}s" for c in clips))
        if not clips:
            missing.append(f"{key}: no clip written")
    print(f"total {total / 1e6:.1f} MB in {OUT}")
    if missing:
        print("MISSING:\n  " + "\n  ".join(missing))
        sys.exit(1)


if __name__ == "__main__":
    build()
