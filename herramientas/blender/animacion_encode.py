"""PNG sequence -> MP4 with Blender's own encoder (the machine has no ffmpeg).
  blender -b --factory-startup --python animacion_encode.py -- <frames dir> <out.mp4> [fps]
Frames must be named f0001.png ... in order."""
import glob
import os
import sys

import bpy

a = sys.argv[sys.argv.index("--") + 1:]
files = sorted(glob.glob(os.path.join(os.path.abspath(a[0]), "f[0-9][0-9][0-9][0-9].png")))
fps = int(a[2]) if len(a) > 2 else 30
sc = bpy.context.scene
w, h = bpy.data.images.load(files[0]).size
sc.render.resolution_x, sc.render.resolution_y, sc.render.resolution_percentage = w, h, 100
sc.render.fps, sc.frame_start, sc.frame_end = fps, 1, len(files)
sc.sequence_editor_create()
strip = sc.sequence_editor.strips.new_image("anim", files[0], 1, 1)
for f in files[1:]:
    strip.elements.append(os.path.basename(f))
sc.render.use_sequencer = True
sc.render.image_settings.media_type = "VIDEO"
sc.render.image_settings.file_format = "FFMPEG"
sc.render.ffmpeg.format = "MPEG4"
sc.render.ffmpeg.codec = "H264"
sc.render.ffmpeg.constant_rate_factor = "HIGH"
sc.render.filepath = os.path.abspath(a[1])
bpy.ops.render.render(animation=True)
print("video:", sc.render.filepath, len(files), "frames", w, "x", h)
