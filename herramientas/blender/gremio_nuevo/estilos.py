"""The two looks of the style sample, and the characters' shade for both (EEVEE: Shader to RGB).
calmed(): A, «realista estilizado». painted(): B, painted anime background. toon(): people, after AnimeToon.shader.
"""
import os
import bpy
import piezas

OWN = piezas.OWN
# scan -> painted map, and what brings the painted map's mean to the scan's, so both looks keep the same palette
PAINT = {"rough_wood": ("madera", (.351/.539, .329/.474, .304/.434)), "plastered_wall": ("revoque", (.574/.737, .568/.705, .543/.672)), "large_floor_tiles_02": ("piedra", (.427/.507, .427/.486, .416/.478)),
         "brown_leather": ("cuero", (.547/.475, .350/.427, .263/.414)), "rough_linen": ("tela", (.569/.588, .569/.562, .569/.544)), "hessian_230": ("tela", (.5/.588, .5/.562, .5/.544)), "dirt_floor": ("piedra", (.586/.507, .498/.486, .411/.478)), "dark_rock": ("piedra", (.3, .3, .3)),
         "acero": ("metal", (.365/.570, .391/.568, .447/.585)), "acero_borde": ("metal", (.630/.570, .662/.568, .729/.585))}
WOODS = ("VigaOscura", "Roble", "RobleOscuro", "RobleClaro", "Piso", "Tablazon")
SHADE = (.50, .39, .45)          # light left in the room's shade: warm violet, never black
SHADE_CLOTH, SHADE_SKIN = (.76, .72, .74), (.80, .60, .58)   # AnimeToon _ShadeColor and SKIN_SHADE_COLOR


def key(path): return os.path.basename(path).replace("_base", "").replace("_diff_2k", "").rsplit(".", 1)[0]


def calmed(base, nor, tint, rough, ns):
    k = key(base) if base else ""; f = os.path.join(OWN, f"A_{k}.jpg")
    if os.path.exists(f): return f, os.path.join(OWN, f"A_{k}_nor.jpg"), tint, min(1, rough + .10), ns * .55
    return base, nor, tint, rough, ns * .6


class Net:
    """Few words for shader nodes."""
    def __init__(self, m): m.use_nodes = True; self.t = m.node_tree; self.m = m
    def node(self, kind, **k):
        n = self.t.nodes.new("ShaderNode" + kind)
        for a, b in k.items(): setattr(n, a, b)
        return n
    def put(self, s, v):
        if isinstance(v, bpy.types.NodeSocket): self.t.links.new(v, s)
        elif hasattr(s.default_value, "__len__"): v = v if hasattr(v, "__len__") else (v,) * 3; s.default_value = (*v[:3], 1) if len(s.default_value) == 4 else v[:3]
        else: s.default_value = v
    def v(self, op, a, b=0.0): n = self.node("VectorMath", operation=op); self.put(n.inputs[0], a); self.put(n.inputs[1], b); return n.outputs["Value" if op == "DOT_PRODUCT" else "Vector"]
    def scale(self, a, k): n = self.node("VectorMath", operation="SCALE"); self.put(n.inputs[0], a); self.put(n.inputs["Scale"], k); return n.outputs[0]
    def f(self, op, a, b=0.0): n = self.node("Math", operation=op); self.put(n.inputs[0], a); self.put(n.inputs[1], b); return n.outputs[0]
    def step(self, lo, hi, x): n = self.node("MapRange", interpolation_type="SMOOTHSTEP"); [self.put(n.inputs[i], q) for i, q in ((0, x), (1, lo), (2, hi), (3, 0), (4, 1))]; return n.outputs[0]
    def mix(self, a, b, t): return self.v("ADD", self.scale(a, self.f("SUBTRACT", 1, t)), self.scale(b, t))
    def light(self, normal=None):
        """Colour of the light that falls here, its strength, and its hue half way to white."""
        d = self.node("BsdfDiffuse"); d.inputs["Color"].default_value = (1, 1, 1, 1)
        if normal: self.put(d.inputs["Normal"], normal)
        s = self.node("ShaderToRGB"); self.t.links.new(d.outputs[0], s.inputs[0]); c = s.outputs[0]; q = self.node("SeparateColor"); self.t.links.new(c, q.inputs[0]); big = self.f("MAXIMUM", q.outputs[0], self.f("MAXIMUM", q.outputs[1], q.outputs[2]))
        return c, big, self.mix(self.scale(c, self.f("DIVIDE", 1, self.f("MAXIMUM", big, .02))), (1, 1, 1), .45)
    def out(self, colour, alpha=None):
        e = self.node("Emission"); self.put(e.inputs[0], colour); o = next(n for n in self.t.nodes if n.type == "OUTPUT_MATERIAL"); s = e.outputs[0]
        if alpha is not None: x = self.node("MixShader"); self.put(x.inputs[0], alpha); self.t.links.new(self.node("BsdfTransparent").outputs[0], x.inputs[1]); self.t.links.new(s, x.inputs[2]); s = x.outputs[0]
        self.t.links.new(s, o.inputs["Surface"])
    def rim(self): n = self.node("LayerWeight"); n.inputs[0].default_value = .5; return self.f("POWER", n.outputs["Facing"], 4)


def painted(m, name):
    base, _, _, tint, _, metal, _ = piezas.MATS[name]; g = Net(m); tone = g.node("VertexColor", layer_name="Tono").outputs[0]
    if base and os.path.basename(base).startswith(("notas", "mapa", "estandarte", "alfombra", "escudo")): f, bal = base, (1, 1, 1)
    elif base: n, bal = PAINT[key(base)]; f = os.path.join(OWN, f"B_{n}.jpg")
    else: f, bal = None, (1, 1, 1)
    grey = sum(tint) / 3; tint = [max(0, grey + (t - grey) * 1.0) * b * w for t, b, w in zip(tint, bal, (1.12, .98, .96) if name in WOODS else (1.05, 1.0, .90) if name == "Revoque" else (1, 1, 1))]  # a cleaner palette
    a = g.v("MULTIPLY", tone, tint)
    if f:
        im = g.node("TexImage"); im.image = bpy.data.images.load(f, check_existing=True); c = im.outputs[0]
        if name in ("Piedra", "PiedraOscura", "Argamasa") or "Cuero" in name: c = g.mix(c, (.507, .486, .478) if "Cuero" not in name else (.475, .427, .414), .45)
        if name in ("Piso", "Tablazon"): c = g.mix(c, (.539, .474, .434), .42)
        if name == "Revoque": c = g.mix(c, (.737, .705, .672), .5)
        a = g.v("MULTIPLY", a, c)
    L, big, hue = g.light(); ao = g.node("AmbientOcclusion", samples=8); ao.inputs["Distance"].default_value = .35; near = g.step(.35, .85, ao.outputs["AO"])
    lit = g.step(.40, .66, big); high = g.step(1.0, 2.2, big)
    body = g.v("ADD", g.mix(SHADE, hue, lit), g.scale(hue, g.f("MULTIPLY", high, .38))); body = g.scale(g.v("MULTIPLY", body, g.mix((.66, .55, .62), (1, 1, 1), near)), 1.10)
    if metal > .3:  # a drawn band of shine, as in SalonPintado
        geo = g.node("NewGeometry"); r = g.v("REFLECT", g.scale(geo.outputs["Incoming"], -1), geo.outputs["Normal"]); s = g.node("SeparateXYZ"); g.put(s.inputs[0], r); up = g.f("ADD", g.f("MULTIPLY", s.outputs[2], .5), .5)
        shine = g.f("ADD", g.f("MULTIPLY", g.step(.55, .70, up), .55), g.f("MULTIPLY", g.step(.90, .95, up), 1.1)); body = g.scale(body, g.f("ADD", shine, .55))
    col = g.v("MULTIPLY", a, body); col = g.v("ADD", col, g.scale(g.v("MULTIPLY", a, hue), g.f("MULTIPLY", g.rim(), .22)))
    if name == "Cera": col = g.v("ADD", col, (.10, .055, .02))
    g.out(col); return m


def toon(m):
    """A character's material, whatever it was, with AnimeToon's shade."""
    if m.get("toon") or not m.node_tree: return
    m["toon"] = 1; b = next((n for n in m.node_tree.nodes if n.type == "BSDF_PRINCIPLED"), None); g = Net(m)
    if b: c = b.inputs["Base Color"]; al = b.inputs["Alpha"]
    else:
        im = next((n for n in m.node_tree.nodes if n.type == "TEX_IMAGE" and n.image and "nor" not in n.image.name.lower()), None)
        if not im: return
        c, al = im.outputs[0], im.outputs[1]
    src = lambda s: s if s.is_output else s.links[0].from_socket if s.links else (tuple(s.default_value)[:3] if hasattr(s.default_value, "__len__") else s.default_value)
    colour, alpha = src(c), src(al); skin = any(k in m.name.lower() for k in ("skin", "body", "face", "piel", "mouth", "ear")); metal = b and not b.inputs["Metallic"].links and b.inputs["Metallic"].default_value > .5
    L, big, hue = g.light(); lit = g.step(.42, .58, big); body = g.mix(g.v("MULTIPLY", SHADE_SKIN if skin else SHADE_CLOTH, (.80, .74, .80)), hue, lit)
    if metal: body = g.scale(body, .9)
    if any(k in m.name.lower() for k in ("eye", "iris", "brow", "lash", "white", "highlight")): body = g.mix(body, (1, 1, 1), .5)
    col = g.v("MULTIPLY", colour, body); col = g.v("ADD", col, g.scale(g.v("MULTIPLY", colour, hue), g.f("MULTIPLY", g.rim(), .18)))
    m.surface_render_method = "DITHERED"; g.out(col, None if isinstance(alpha, float) and alpha > .99 else alpha)


def people():
    for o in bpy.data.collections["Figuras"].objects:
        if o.type == "MESH": [toon(s.material) for s in o.material_slots if s.material]
