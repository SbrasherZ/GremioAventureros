"""Promo trailer: Unity clips (PNG sequences from the RecordTrailer* PlayMode tests) + promo stills + CC0 music + captions.
Args after --: <out.mp4> <es|en> [ligero]  (ligero: low bitrate, under Discord's 10 MB upload limit; otherwise high quality)
  D:\\Blender\\blender.exe -b --factory-startup --python trailer_montaje.py -- <out.mp4>
Clips: Juego/Logs/trailer/<clip>/f0001.png...  Stills: docs/galeria/difusion/.  Music: CC0, see Juego/Assets/Terceros/LEEME.md."""
import glob
import os
import sys

import bpy

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
TRAILER = os.path.join(ROOT, "Juego", "Logs", "trailer")
STILLS = os.path.join(ROOT, "docs", "galeria", "difusion")
MUSIC = os.path.join(ROOT, "Juego", "Assets", "Resources", "Sonido", "musica")
FONT = os.path.join(ROOT, "Juego", "Assets", "Resources", "Interfaz", "texgyrepagella-regular.otf")  # the game's own serif
LIGHT_KBPS = 1300  # keeps ~60 s under Discord's 10 MB upload limit
FPS, STILL_SECONDS, END_SECONDS = 30, 3, 4
STILL_ZOOM = 1.08  # slow push-in on stills

# (kind, source, Spanish, English, music): clips play whole, stills hold STILL_SECONDS; music starts on that shot.
SHOTS = [
    ("clip", "7_pueblo_crece", "El pueblo arranca vacío y crece con casas y negocios", "Start with an empty town and watch it grow", "music_town_1.ogg"),
    ("clip", "2_plaza", "Tu chat entra al juego como aventureros", "Your stream chat joins the game as adventurers", None),
    ("clip", "3_mostrador", "Atendé el mostrador y armá grupos para las misiones", "Run the counter and send parties on quests", None),
    ("clip", "6_bosque", "Salí a hacer los encargos del tablón", "Take on errands from the board yourself", "music_forest_1.ogg"),
    ("clip", "5_cueva", "Explorá cuevas y mazmorras que cambian cada vez", "Explore caves and dungeons that change every run", None),
    ("clip", "8_arena_grupo:200", "Tus aventureros pelean con sus propias habilidades", "Your adventurers fight with their own skills", "music_combat_1.ogg"),
    ("still", "3_ventana_de_estado.jpg", "Clases, niveles y ventana de estado", "Classes, levels and a status window", None),
    ("still", "4_armaduras.jpg", "Armaduras y armas de distinta rareza", "Armour and weapons of every rarity", None),
]
TITLE = "GUILDMASTER RESPAWN"
END_TEXT = {"es": "GUILDMASTER RESPAWN\nEn desarrollo (pre-alfa)\nSeguilo en Discord",
            "en": "GUILDMASTER RESPAWN\nIn development (pre-alpha)\nFollow it on Discord"}

args = sys.argv[sys.argv.index("--") + 1:]
out, lang, light = os.path.abspath(args[0]), args[1], "ligero" in args[2:]
assert lang in END_TEXT, "language: es or en"
SCALE = 2 / 3 if light else 1  # light: 720p, since at 10 MB 1080p smeared the small walking figures into blocks
sc = bpy.context.scene
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = round(1920 * SCALE), round(1080 * SCALE), 100
sc.render.fps = FPS
sc.view_settings.view_transform = "Standard"  # the frames are already graded by the game; AgX would wash them out
font = bpy.data.fonts.load(FONT)
seq = sc.sequence_editor_create()
strips = seq.strips


def text(caption, start, length, size=64, y=0.12, box=True):
    try:
        t = strips.new_effect("txt", "TEXT", 3, frame_start=start, length=length)
    except TypeError:
        t = strips.new_effect("txt", "TEXT", 3, frame_start=start, frame_end=start + length)
    t.text, t.font_size, t.font = caption, size * SCALE, font
    t.location = (0.5, y)
    t.anchor_x, t.anchor_y = "CENTER", "BOTTOM"
    t.use_shadow = True
    t.use_box, t.box_color, t.box_margin = box, (0, 0, 0, 0.45), 0.015
    return t


frame = 1
music = []  # (track, first frame)
for i, (kind, src, es, en, track) in enumerate(SHOTS):
    if track:
        music.append((track, frame))
    if kind == "clip":
        src, _, keep = src.partition(":")  # "clip:N" keeps its first N frames
        files = sorted(glob.glob(os.path.join(TRAILER, src, "f[0-9][0-9][0-9][0-9].png")))[:int(keep) if keep else None]
        assert files, f"no frames for {src}: run its RecordTrailer test first"
        s = strips.new_image(src, files[0], 1, frame, fit_method="FILL")
        for f in files[1:]:
            s.elements.append(os.path.basename(f))
        length = len(files)
    else:
        length = STILL_SECONDS * FPS
        s = strips.new_image(src, os.path.join(STILLS, src), 1, frame, fit_method="FILL")
        s.frame_final_duration = length
        fit = s.transform.scale_x  # FILL's own scale (below 1 at 720p); the push-in multiplies it
        for at, scale in ((frame, fit), (frame + length - 1, fit * STILL_ZOOM)):
            s.transform.scale_x = s.transform.scale_y = scale
            s.transform.keyframe_insert("scale_x", frame=at)
            s.transform.keyframe_insert("scale_y", frame=at)
    caption = es if lang == "es" else en
    if i == 0:
        text(TITLE + "\n" + caption, frame + 6, length - 12, size=80, y=0.40)
    else:
        text(caption, frame + 6, length - 12, y=0.10 if kind == "clip" else 0.03)
    frame += length

# End card on black.
try:
    black = strips.new_effect("fin", "COLOR", 1, frame_start=frame, length=END_SECONDS * FPS)
except TypeError:
    black = strips.new_effect("fin", "COLOR", 1, frame_start=frame, frame_end=frame + END_SECONDS * FPS)
black.color = (0.02, 0.02, 0.03)
text(END_TEXT[lang], frame + 6, END_SECONDS * FPS - 6, size=72, y=0.35, box=False)
last = frame + END_SECONDS * FPS - 1

# Music: each track from its shot to the next one's, crossfaded over a second.
for n, (name, start) in enumerate(music):
    end = music[n + 1][1] + 15 if n + 1 < len(music) else last
    start = max(1, start - 15)
    snd = strips.new_sound(name, os.path.join(MUSIC, name), 5 + n % 2, start)
    snd.frame_final_end = end + 1
    for at, vol in ((start, 0.0), (start + 30, 0.8), (end - 30, 0.8), (end, 0.0)):
        snd.volume = vol
        snd.keyframe_insert("volume", frame=at)

sc.frame_start, sc.frame_end = 1, last
sc.render.use_sequencer = True
sc.render.image_settings.media_type = "VIDEO"
sc.render.image_settings.file_format = "FFMPEG"
sc.render.ffmpeg.format = "MPEG4"
sc.render.ffmpeg.codec = "H264"
if light:
    sc.render.ffmpeg.constant_rate_factor = "NONE"
    sc.render.ffmpeg.video_bitrate = sc.render.ffmpeg.minrate = LIGHT_KBPS
    sc.render.ffmpeg.maxrate = LIGHT_KBPS * 2
else:
    sc.render.ffmpeg.constant_rate_factor = "HIGH"
sc.render.ffmpeg.gopsize = FPS * 8  # a keyframe every second pulsed the picture each second, worst at low bitrate
sc.render.ffmpeg.ffmpeg_preset = "BEST"
sc.render.ffmpeg.audio_codec = "AAC"
sc.render.ffmpeg.audio_bitrate = 128
sc.render.filepath = out
bpy.ops.render.render(animation=True)
print("video:", out, last, "frames,", round(last / FPS, 1), "s")
