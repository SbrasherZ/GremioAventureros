"""Render setup shared by the sheets and the scene."""
import bpy, math, os
from mathutils import Vector
HDR = r"E:\GremioAventureros\herramientas\blender\descargas\polyhaven\cobblestone_parish_road_1k.hdr"


def engine(samples=64, cycles=True):
    s = bpy.context.scene; s.render.engine = "CYCLES" if cycles else "BLENDER_EEVEE"
    if cycles:
        pr = bpy.context.preferences.addons["cycles"].preferences; pr.compute_device_type = "HIP"; pr.get_devices()
        for d in pr.devices: d.use = d.type == "HIP"
        s.cycles.device = "GPU" if any(d.type == "HIP" for d in pr.devices) else "CPU"
        s.cycles.samples = samples; s.cycles.use_denoising = True; s.cycles.denoiser = "OPENIMAGEDENOISE"; s.cycles.max_bounces = 6; s.cycles.transparent_max_bounces = 12; s.cycles.sample_clamp_indirect = 4; s.cycles.caustics_reflective = s.cycles.caustics_refractive = False
        print("DISPOSITIVO", s.cycles.device)
    s.view_settings.view_transform = "AgX"; s.view_settings.look = "AgX - Medium High Contrast"
    s.render.image_settings.file_format = "JPEG"; s.render.image_settings.quality = 93


def world(strength=.6, tint=None):
    w = bpy.data.worlds.new("Cielo"); bpy.context.scene.world = w; w.use_nodes = True; n = w.node_tree
    e = n.nodes.new("ShaderNodeTexEnvironment"); e.image = bpy.data.images.load(HDR, check_existing=True); n.links.new(e.outputs[0], n.nodes["Background"].inputs[0]); n.nodes["Background"].inputs[1].default_value = strength


def area(loc, to, size, watts, col=(1, .9, .78)):
    l = bpy.data.lights.new("Area", "AREA"); l.size, l.energy, l.color = size, watts, col; o = bpy.data.objects.new("Area", l); o.location = loc; o.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); bpy.context.scene.collection.objects.link(o); return o


def camera(loc, to, fov):
    c = bpy.data.cameras.new("Cam"); c.sensor_fit = "VERTICAL"; c.angle_y = math.radians(fov); c.clip_start = .03; o = bpy.data.objects.new("Cam", c); o.location = loc; o.rotation_euler = (Vector(to) - Vector(loc)).to_track_quat("-Z", "Y").to_euler(); bpy.context.scene.collection.objects.link(o); bpy.context.scene.camera = o; return o


def sheet_scene(obs, width, fov=24, eye=1.35, side=0.0):
    engine(48); world(.35); import piezas
    p = piezas.Piece("Suelo"); p.sheet(lambda u, v: (width / 2 + (u - .5) * 40, -14 + v * 18, 0), 1, 1, "Revoque", thick=.001); g = p.finish(); g.location.z = -.0006
    p = piezas.Piece("Fondo"); p.sheet(lambda u, v: (width / 2 + (u - .5) * 40, 3.2, v * 9), 1, 1, "Revoque", thick=.001, tone=.8); p.finish()
    h = max(max((o.matrix_world @ Vector(b)).z for b in o.bound_box) for o, _ in obs)
    lo = min(0, min(min((o.matrix_world @ Vector(b)).z for b in o.bound_box) for o, _ in obs)); bpy.context.view_layer.update()
    sc = bpy.context.scene; asp = max(.6, min(5, (width + .3) / (h - lo + .40))); sc["asp"] = asp
    d = max((width + .3) / asp, h - lo + .40) / 2 / math.tan(math.radians(fov / 2)) + .6
    camera((width / 2 + side * d, -d, (h + lo) / 2 + d * .20), (width / 2, 0, (h + lo) / 2), fov); area((width / 2 - 2.5, -3.2, 3.6), (width / 2, 0, .5), 1.6, 260); area((width / 2 + 3.2, -1.8, 2.2), (width / 2, 0, .6), 1.2, 70, (.75, .85, 1)); area((width / 2 + 1, 2.6, 3), (width / 2, 0, .8), 1.0, 90)


def render(path, w=1920, h=1080):
    s = bpy.context.scene
    if "asp" in s: h = int(w / s["asp"])
    s.render.resolution_x, s.render.resolution_y, s.render.filepath = w, h, path; bpy.ops.render.render(write_still=True); print("LISTO", path)
