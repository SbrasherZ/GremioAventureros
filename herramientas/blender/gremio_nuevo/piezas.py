"""Mesh builder and materials of the sample guild hall. Every solid is a chamfered sweep whose edges are worn unevenly, with
its grain along its length, UVs in metres and its tone in the vertex colour "Tono" (nothing is baked: FBX keeps it all).
"""
import math, os, random
import bpy
from mathutils import Matrix, Vector, noise

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.normpath(os.path.join(HERE, "..", "..", ".."))
THIRD = os.path.join(ROOT, "Juego", "Assets", "Resources", "Terceros", "Edificios")
CAVE = os.path.join(ROOT, "Juego", "Assets", "Resources", "Terceros", "Cueva", "texturas")
STEEL = os.path.join(ROOT, "Juego", "Assets", "Resources", "Armaduras", "texturas")
OWN = os.path.join(HERE, "texturas")

# name: (base map, normal map, metres per tile, tint, roughness, metal, normal strength)
T = lambda n: (os.path.join(THIRD, n, n + "_base.jpg"), os.path.join(THIRD, n, n + "_nor.jpg"))
C = lambda n: (os.path.join(CAVE, n, n + "_diff_2k.jpg"), os.path.join(CAVE, n, n + "_nor_gl_2k.jpg"))
S = lambda n: (os.path.join(STEEL, n + "_base.png"), os.path.join(STEEL, n + "_nor.png"))
O = lambda n: (os.path.join(OWN, n), None)
MATS = {
    "VigaOscura": (*T("rough_wood"), 1.7, (0.44, 0.255, 0.140), 0.72, 0, 1.0),
    "Roble": (*T("rough_wood"), 1.15, (0.90, 0.50, 0.255), 0.55, 0, 0.7),
    "RobleOscuro": (*T("rough_wood"), 1.15, (0.42, 0.205, 0.105), 0.5, 0, 0.7),
    "RobleClaro": (*T("rough_wood"), 1.15, (1.22, 0.78, 0.43), 0.6, 0, 0.7),
    "Piso": (*T("rough_wood"), 1.9, (0.88, 0.55, 0.32), 0.5, 0, 0.8),
    "Tablazon": (*T("rough_wood"), 1.9, (0.66, 0.415, 0.25), 0.8, 0, 0.8),
    "Revoque": (*T("plastered_wall"), 2.2, (1.10, 1.0, 0.85), 0.92, 0, 1.0),
    "Piedra": (*T("large_floor_tiles_02"), 2.6, (1.02, 0.90, 0.75), 0.82, 0, 1.2),
    "PiedraOscura": (*T("large_floor_tiles_02"), 2.6, (0.50, 0.43, 0.37), 0.85, 0, 1.2),
    "Argamasa": (*T("dirt_floor"), 1.5, (0.42, 0.37, 0.32), 0.95, 0, 0.6),
    "Hierro": (*S("acero"), 0.8, (0.20, 0.195, 0.20), 0.5, 0.85, 0.8),
    "Acero": (*S("acero"), 0.8, (0.92, 0.94, 1.0), 0.3, 0.95, 0.6),
    "Laton": (*S("acero_borde"), 0.6, (0.90, 0.60, 0.24), 0.34, 0.95, 0.6),
    "Cuero": (*T("brown_leather"), 0.5, (0.62, 0.32, 0.18), 0.5, 0, 0.9),
    "CueroRojo": (*T("brown_leather"), 0.5, (0.50, 0.115, 0.085), 0.45, 0, 0.9),
    "CueroAzul": (*T("brown_leather"), 0.5, (0.13, 0.22, 0.42), 0.45, 0, 0.9),
    "CueroVerde": (*T("brown_leather"), 0.5, (0.16, 0.32, 0.18), 0.45, 0, 0.9),
    "Lino": (*T("rough_linen"), 0.5, (1.08, 0.92, 0.70), 0.95, 0, 0.8),
    "Cuerda": (*T("hessian_230"), 0.25, (0.95, 0.70, 0.42), 0.95, 0, 1.0),
    "Papel": (*T("rough_linen"), 0.7, (1.20, 1.03, 0.78), 0.9, 0, 0.15),
    "Notas": (*O("notas.png"), 1, (1, 1, 1), 0.9, 0, 0),
    "Mapa": (*O("mapa.png"), 1, (1, 1, 1), 0.9, 0, 0),
    "Estandarte": (*O("estandarte.png"), 1, (1, 1, 1), 0.95, 0, 0),
    "Alfombra": (*O("alfombra.png"), 1, (1, 1, 1), 1.0, 0, 0),
    "Escudo": (*O("escudo.png"), 1, (1, 1, 1), 0.45, 0.1, 0),
    "Pintura": (None, None, 1, (1.15, 0.92, 0.52), 0.55, 0, 0),
    "Cera": (None, None, 1, (0.93, 0.85, 0.66), 0.5, 0, 0),
    "Lacre": (None, None, 1, (0.55, 0.05, 0.04), 0.35, 0, 0),
    "PocionRoja": (None, None, 1, (0.62, 0.02, 0.03), 0.10, 0, 0),
    "PocionAzul": (None, None, 1, (0.03, 0.10, 0.60), 0.10, 0, 0),
    "PocionVerde": (None, None, 1, (0.03, 0.36, 0.09), 0.10, 0, 0),
    "Ceramica": (*T("plastered_wall"), 0.8, (0.62, 0.30, 0.17), 0.4, 0, 0.6),
    "Carbon": (*C("dark_rock"), 0.6, (0.30, 0.27, 0.25), 0.95, 0, 1.0),
}
EMIT = {"Llama": ((1.0, 0.40, 0.07), 1.7), "LlamaClara": ((1.0, 0.74, 0.28), 2.4), "Brasa": ((1.0, 0.20, 0.03), 5.0)}
EMIT |= {"Magia": ((0.04, 0.45, 1.0), 2.2), "Cristal": ((0.03, 0.36, 0.95), .60)} | {f"Esmalte{i}": (c, .10) for i, c in enumerate(((.30, .018, .014), (.014, .05, .24), (.36, .085, .012), (.012, .085, .075), (.025, .13, .025), (.02, .16, .34), (.085, .014, .19), (.36, .035, .11)))}   # one enamel per class, in the game's AdventurerClass order
GLASS = {"Vidrio": (1.0, 0.86, 0.60), "VidrioAzul": (0.35, 0.55, 0.95), "VidrioRojo": (0.95, 0.25, 0.18), "VidrioVerde": (0.35, 0.75, 0.40), "VitralAzul": (0.02, 0.09, 0.62), "VitralRojo": (0.62, 0.02, 0.02), "VitralVerde": (0.02, 0.30, 0.08), "VitralOro": (0.95, 0.52, 0.08)}


ESTILO = os.environ.get("ESTILO", "")   # "A": scans without photo noise; "B": painted anime background; "": the scans as they are
THICK, SOFTER = (1.14, 1.75) if ESTILO == "B" else (1.0, 1.0)  # thin members and chamfers of the painted look


CALIDAD = os.environ.get("CALIDAD", "alta")   # the game's graphics: alta as modelled; media and baja keep every shape within `TOL` and spend less on what is not seen
TOL = {"alta": 0, "media": .0012, "baja": .003}[CALIDAD]; MEDIA, BAJA = CALIDAD == "media", CALIDAD == "baja"


def sides(n, r):
    """Fewest sides of a round of radius r that stay within TOL of it."""
    return n if not TOL or n <= 6 else min(n, max(6 if n < 20 else 10, math.ceil(math.pi / math.acos(max(-1, 1 - TOL / max(r, TOL * 1.01))))))


def tile_of(mat): return MATS[mat][2] if mat in MATS else 1.0


def material(name):
    m = bpy.data.materials.get(name)
    if m: return m
    m = bpy.data.materials.new(name)
    m.use_nodes = True
    nt = m.node_tree; N, L = nt.nodes, nt.links
    b = N["Principled BSDF"]
    if name in EMIT:
        col, k = EMIT[name]
        b.inputs["Base Color"].default_value = (*col, 1); b.inputs["Emission Color"].default_value = (*col, 1)
        b.inputs["Emission Strength"].default_value = k
        if name == "Cristal": b.inputs["Roughness"].default_value = .12
        if name.startswith("Esmalte"): b.inputs["Roughness"].default_value = .22
        if name.startswith("Llama"):  # soft: the border of the tongue is clear and red, the middle yellow, with licks running up
            mk = lambda t: N.new("ShaderNode" + t); e, tr, mx, lw, ramp, al = mk("Emission"), mk("BsdfTransparent"), mk("MixShader"), mk("LayerWeight"), mk("ValToRGB"), mk("MapRange"); lw.inputs[0].default_value = .5; co, mp, no, su = mk("TexCoord"), mk("Mapping"), mk("TexNoise"), mk("Math")
            mp.inputs["Scale"].default_value = (1, 1, .28); no.inputs["Scale"].default_value = 13; L.new(co.outputs["Object"], mp.inputs[0]); L.new(mp.outputs[0], no.inputs["Vector"]); su.operation = "MULTIPLY_ADD"; su.inputs[1].default_value = .9; L.new(no.outputs[0], su.inputs[0]); L.new(lw.outputs["Facing"], su.inputs[2])
            c = ramp.color_ramp; c.elements[0].position, c.elements[0].color = .45, (1, .62, .20, 1); c.elements[1].position, c.elements[1].color = 1.0, (1, .13, .015, 1); L.new(su.outputs[0], ramp.inputs[0]); L.new(ramp.outputs[0], e.inputs[0]); e.inputs[1].default_value = k * .8
            for i, q in ((1, 1.15), (2, .55), (3, 0), (4, .85)): al.inputs[i].default_value = q
            L.new(su.outputs[0], al.inputs[0]); L.new(al.outputs[0], mx.inputs[0]); L.new(tr.outputs[0], mx.inputs[1]); L.new(e.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], next(n for n in N if n.type == "OUTPUT_MATERIAL").inputs[0]); m.surface_render_method = "BLENDED"
        return m
    if name in GLASS:
        b.inputs["Base Color"].default_value = (*GLASS[name], 1); b.inputs["Roughness"].default_value = 0.08
        b.inputs["Alpha"].default_value = 0.22
        if name.startswith("Vitral"):   # stained glass tints what comes through it
            t = N.new("ShaderNodeBsdfTransparent"); t.inputs[0].default_value = (*GLASS[name], 1); mx = N.new("ShaderNodeMixShader"); mx.inputs[0].default_value = .12; L.new(t.outputs[0], mx.inputs[1]); L.new(b.outputs[0], mx.inputs[2]); L.new(mx.outputs[0], next(n for n in N if n.type == "OUTPUT_MATERIAL").inputs[0])
        m.surface_render_method = "BLENDED"; m.use_transparent_shadow = True
        return m
    if ESTILO == "B": import estilos; return estilos.painted(m, name)
    base, nor, tile, tint, rough, metal, ns = MATS[name]
    if ESTILO == "A": import estilos; base, nor, tint, rough, ns = estilos.calmed(base, nor, tint, rough, ns)
    if TOL and base:   # media: the same maps at half size, as the game drops them; baja: no relief map, its shading is painted into a 512 px base
        k = os.path.splitext(os.path.basename(base))[0]; d = os.path.join(OWN, CALIDAD); q = [os.path.join(d, os.path.splitext(os.path.basename(f))[0] + ".jpg") if f else None for f in (base, nor)]
        if os.path.exists(q[0]): base, nor = q[0], q[1] if MEDIA else None
    b.inputs["Metallic"].default_value = metal
    vc = N.new("ShaderNodeVertexColor"); vc.layer_name = "Tono"
    mul = N.new("ShaderNodeVectorMath"); mul.operation = "MULTIPLY"; mul.inputs[1].default_value = tint
    L.new(vc.outputs["Color"], mul.inputs[0])
    if base:
        im = N.new("ShaderNodeTexImage"); im.image = bpy.data.images.load(base, check_existing=True)
        mm = N.new("ShaderNodeVectorMath"); mm.operation = "MULTIPLY"
        L.new(im.outputs["Color"], mm.inputs[0]); L.new(mul.outputs[0], mm.inputs[1]); L.new(mm.outputs[0], b.inputs["Base Color"])
        bw = N.new("ShaderNodeRGBToBW"); L.new(im.outputs["Color"], bw.inputs[0])  # dark grain is rougher
        mr = N.new("ShaderNodeMapRange"); L.new(bw.outputs[0], mr.inputs[0])
        mr.inputs[1].default_value, mr.inputs[2].default_value = 0.05, 0.6
        mr.inputs[3].default_value, mr.inputs[4].default_value = min(1, rough + 0.22), max(0.1, rough - 0.08)
        L.new(mr.outputs[0], b.inputs["Roughness"])
    else:
        L.new(mul.outputs[0], b.inputs["Base Color"]); b.inputs["Roughness"].default_value = rough
    if nor and ns:
        ni = N.new("ShaderNodeTexImage"); ni.image = bpy.data.images.load(nor, check_existing=True); ni.image.colorspace_settings.name = "Non-Color"
        nm = N.new("ShaderNodeNormalMap"); nm.inputs[0].default_value = ns
        L.new(ni.outputs["Color"], nm.inputs["Color"]); L.new(nm.outputs[0], b.inputs["Normal"])
    if name == "Cera": b.inputs["Emission Color"].default_value = (1, .6, .25, 1); b.inputs["Emission Strength"].default_value = 0.12
    return m


def rot(axis, deg): return Matrix.Rotation(math.radians(deg), 4, axis)
def at(x, y, z): return Matrix.Translation((x, y, z))


class Piece:
    """One exportable object: a single mesh, pivot in the middle of its base, front to -Y."""

    def __init__(self, name, seed=1):
        self.name, self.rng = name, random.Random(seed * 7919 + sum(map(ord, name)))
        self.v, self.f, self.uv, self.col, self.mi, self.mats = [], [], [], [], [], []
        self.stack = [Matrix.Identity(4)]
        self.parts = []      # (label, first vertex, last vertex) of every solid, for measuring
        self.lights = []     # (kind, local position, watts, radius)
        self.label = ""

    # transforms
    def push(self, m): self.stack.append(self.stack[-1] @ m); return self
    def pop(self): self.stack.pop()

    def _add(self, verts, faces, uvs, cols, mat):
        if mat not in self.mats: self.mats.append(mat)
        k, base, M = self.mats.index(mat), len(self.v), self.stack[-1]
        self.v += [M @ Vector(p) for p in verts]
        flip = M.determinant() < 0
        for f, u, c in zip(faces, uvs, cols):
            if flip: f, u = f[::-1], u[::-1]
            self.f.append([base + i for i in f]); self.uv.append(u); self.col.append(c); self.mi.append(k)
        self.parts.append((self.label or mat, base, len(self.v)))

    def _tone(self, tone, vary):
        t = 1 + self.rng.uniform(-vary, vary); w = self.rng.uniform(-vary, vary) * 0.35
        if not isinstance(tone, tuple): tone = (tone,) * 3
        return (tone[0] * t * (1 + w), tone[1] * t, tone[2] * t * (1 - w))

    # solids
    def sweep(self, path, size, mat, up=(0, 0, 1), c=0.008, hew=0.0, seg=0.45, tone=1.0, vary=0.10, wear=0.28, n=0, caps=True):
        """Section `size` (across, along up), one or one per point, along `path`. n > 0: a round section of n sides instead."""
        if ESTILO == "B":
            c *= SOFTER; wear *= 1.5; hew *= .6; fat = lambda q: tuple(x * THICK for x in q) if .012 < min(q) and max(q) < .075 and not n else q; size = [fat(q) for q in size] if isinstance(size, list) else fat(size)
        if TOL:
            s0 = size[0] if isinstance(size, list) else size
            if hew: seg *= 2.2 if MEDIA else 5
            else: seg = 0
            if BAJA and c <= .0065: c = 0
            if BAJA: hew = hew if hew > .003 else 0; seg = seg if hew else 0
            if n: n = min(n, max(5, sides(n, max(s0) / 2)))
        P = [Vector(p) for p in path]; rng = self.rng; M = MATS.get(mat); tile = M[2] if M else 1.0
        sizes = size if isinstance(size, list) else [size] * len(P)
        Q, Z = [P[0]], [sizes[0]]
        for i in range(1, len(P)):
            k = max(1, round((P[i] - P[i-1]).length / seg)) if (hew or n == 0) and seg else 1
            for j in range(1, k + 1):
                t = j / k; Q.append(P[i-1].lerp(P[i], t)); Z.append(tuple(a + (b - a) * t for a, b in zip(sizes[i-1], sizes[i])))
        total = [0.0]
        for i in range(1, len(Q)): total.append(total[-1] + (Q[i] - Q[i-1]).length)
        off, ph = Vector((rng.uniform(0, 50), rng.uniform(0, 50), rng.uniform(0, 50))), (rng.random(), rng.random())
        tone3 = self._tone(tone, vary); ring_pts, us = [], []
        up0 = Vector(up).normalized()

        def ring(i, inset, shift):
            t = (Q[min(i+1, len(Q)-1)] - Q[max(i-1, 0)]).normalized()
            s = t.cross(up0); s = s.normalized() if s.length > 1e-4 else t.orthogonal().normalized(); u = s.cross(t)
            w, h = Z[i][0] / 2, Z[i][1] / 2; o = Q[i] + t * shift; pts = []
            if n:
                for j in range(n):
                    a = 2 * math.pi * j / n; r = 1 + (hew / max(w, 1e-3)) * noise.noise(off + Vector((math.cos(a), math.sin(a), total[i] * 3)))
                    pts.append(o + s * (math.cos(a) * max(w - inset, w * .2) * r) + u * (math.sin(a) * max(h - inset, h * .2) * r))
                return pts
            for j, (sx, sy) in enumerate(((-1, -1), (1, -1), (1, 1), (-1, 1))):
                cc = min(c * (1 + 0.75 * noise.noise(off * (j + 1.3) + Vector((total[i] * 2.3, 0, 0)))) if hew else c, w * .8, h * .8)
                d = hew * noise.noise(off * (j + 2.7) + Vector((total[i] * 1.9, 0, 0))), hew * noise.noise(off * (j + 4.1) + Vector((total[i] * 1.9, 0, 0)))
                x, y = sx * (w - inset + d[0]), sy * (h - inset + d[1])
                if not c: pts.append(o + s * x + u * y); continue   # a plain corner
                a, b = (x - sx * cc, y), (x, y - sy * cc)
                for q in ((b, a) if j in (0, 2) else (a, b)): pts.append(o + s * q[0] + u * q[1])
            return pts

        e = min(c, total[-1] * .2) if caps else 0; z0 = Z[0]; eps = 0 if hew or n or not BAJA else min(.0003 * (len(self.parts) % 5), min(z0) * .08, total[-1] * .02)   # pieces that lost their hewing, a hair apart: no two faces in one plane, which would flicker
        if e: ring_pts.append(ring(0, e + eps, eps)); us.append(0)
        for i in range(len(Q)):
            shift = e + eps if i == 0 else (-e - eps if i == len(Q) - 1 else 0)
            ring_pts.append(ring(i, eps, shift)); us.append(total[i] + shift)
        if e: ring_pts.append(ring(len(Q) - 1, e + eps, -eps)); us.append(total[-1])
        m = len(ring_pts[0]); V = [p for r in ring_pts for p in r]; F, U, K = [], [], []
        per = [0.0]
        mid = ring_pts[len(ring_pts) // 2]
        for j in range(m): per.append(per[-1] + (mid[(j+1) % m] - mid[j]).length)
        for i in range(len(ring_pts) - 1):
            for j in range(m):
                a, b = i * m + j, i * m + (j + 1) % m
                F.append([a, b, b + m, a + m])
                u0, u1 = us[i] / tile + ph[0], us[i+1] / tile + ph[0]; v0, v1 = per[j] / tile + ph[1], per[j+1] / tile + ph[1]
                U.append([(u0, v0), (u0, v1), (u1, v1), (u1, v0)])
                edge = (not n and c and j % 2 == 0) or (e and i in (0, len(ring_pts) - 2))
                K.append(tuple(x * (1 + wear) for x in tone3) if edge else tone3)
        if caps:
            for r, order in ((0, -1), (len(ring_pts) - 1, 1)):
                idx = [r * m + j for j in range(m)][::order]
                o = Q[0] if r == 0 else Q[-1]; t = (Q[1] - Q[0]).normalized() if r == 0 else (Q[-1] - Q[-2]).normalized()
                s = t.orthogonal().normalized(); u = s.cross(t)
                F.append(idx); U.append([((V[i] - o).dot(s) / tile * .5 + ph[1], (V[i] - o).dot(u) / tile * .5 + ph[0]) for i in idx]); K.append(tuple(x * .8 for x in tone3))
        self._add(V, [q[::-1] for q in F], [q[::-1] for q in U], K, mat)   # out: the ring runs clockwise seen from its end

    def beam(self, a, b, w, h, mat="VigaOscura", up=(0, 0, 1), c=0.014, hew=0.006, **k): self.sweep([a, b], (w, h), mat, up, c, hew, **k)

    def box(self, center, size, mat="Roble", grain=None, c=0.006, hew=0.0012, **k):
        x, y, z = center; g = grain if grain is not None else max(range(3), key=lambda i: size[i])
        d = [0, 0, 0]; d[g] = size[g] / 2
        up = (0, 0, 1) if g != 2 else (0, 1, 0)
        sec = (size[1], size[2]) if g == 0 else (size[0], size[2]) if g == 1 else (size[0], size[1])
        self.sweep([(x-d[0], y-d[1], z-d[2]), (x+d[0], y+d[1], z+d[2])], sec, mat, up, c, hew, **k)

    def lathe(self, prof, mat, n=20, tone=1.0, vary=0.08, m=None, wob=0.0):
        """`prof`: (radius, height) from the bottom up. Closed at both ends."""
        if m: self.push(m)
        n = sides(n, max(r for r, _ in prof)); tile = tile_of(mat); t3 = self._tone(tone, vary); ph = (self.rng.random(), self.rng.random())
        prof = [(max(r, 1e-4), z) for r, z in prof]; V, F, U, K = [], [], [], []
        off = Vector((self.rng.uniform(0, 9), 0, 0)); s = [0.0]
        for i in range(1, len(prof)): s.append(s[-1] + math.dist(prof[i], prof[i-1]))
        rm = max(r for r, _ in prof)
        for r, z in prof:
            for j in range(n):
                a = 2 * math.pi * j / n; q = r * (1 + wob * noise.noise(off + Vector((math.cos(a), math.sin(a), z * 6)))); V.append((q * math.cos(a), q * math.sin(a), z))
        for i in range(len(prof) - 1):
            for j in range(n):
                a, b = i * n + j, i * n + (j + 1) % n; F.append([a, b, b + n, a + n])
                v0, v1 = j / n * 2 * math.pi * rm / tile + ph[1], (j + 1) / n * 2 * math.pi * rm / tile + ph[1]
                U.append([(s[i] / tile + ph[0], v0), (s[i] / tile + ph[0], v1), (s[i+1] / tile + ph[0], v1), (s[i+1] / tile + ph[0], v0)]); K.append(t3)
        for r, o in ((0, -1), (len(prof) - 1, 1)):
            idx = [r * n + j for j in range(n)][::o]; F.append(idx); U.append([(V[i][0] / tile + ph[0], V[i][1] / tile + ph[1]) for i in idx]); K.append(t3)
        self._add(V, F, U, K, mat)
        if m: self.pop()

    def hoop(self, center, radius, width, thick, mat="Hierro", n=32, m=None, tone=1.0):
        """A flat band round Z: `width` tall, `thick` across."""
        if m: self.push(m)
        n = sides(n, radius); x, y, z = center; w, V, F, U, K = width / 2, [], [], [], []; t3 = self._tone(tone, .1); tile = tile_of(mat)
        b = min(w, thick) * .3
        sec = [(0, -w), (thick - b, -w), (thick, -w + b), (thick, w - b), (thick - b, w), (0, w)]; k = len(sec)
        for j in range(n):
            a = 2 * math.pi * j / n
            for r, h in sec: V.append((x + (radius + r) * math.cos(a), y + (radius + r) * math.sin(a), z + h))
        for j in range(n):
            for i in range(k):
                a, a2, q, q2 = j * k + i, j * k + (i + 1) % k, ((j + 1) % n) * k + i, ((j + 1) % n) * k + (i + 1) % k
                F.append([a, q, q2, a2]); u0, u1 = j / n * 6.28 * radius / tile, (j + 1) / n * 6.28 * radius / tile
                U.append([(u0, i * w / tile), (u1, i * w / tile), (u1, (i + 1) * w / tile), (u0, (i + 1) * w / tile)]); K.append(t3)
        self._add(V, F, U, K, mat)
        if m: self.pop()

    def prism(self, outline, depth, mat, c=0.006, tone=1.0, vary=0.08, grain=0, fit=None, wear=.28, hew=0.0):
        """`outline` counter-clockwise in (x, z), extruded along Y from -depth/2 (front) to depth/2. fit: UVs over its own bounds."""
        if ESTILO == "B": c *= 1.5
        if sum(p[0] * q[1] - q[0] * p[1] for p, q in zip(outline, list(outline[1:]) + [outline[0]])) < 0: outline = list(outline)[::-1]   # a clockwise one would come out inside out
        n = len(outline); O2 = [Vector(p) for p in outline]; tile = tile_of(mat); t3 = self._tone(tone, vary)
        ph = (self.rng.random(), self.rng.random()); off = Vector((self.rng.uniform(0, 30), 7, 3))
        if hew: O2 = [p + Vector((hew * noise.noise(off + Vector((p.x * 7, p.y * 7, 0))), hew * noise.noise(off + Vector((p.x * 7, p.y * 7, 9))))) for p in O2]
        inn = []
        for i in range(n):
            a, b, d = O2[i-1], O2[i], O2[(i+1) % n]; e1, e2 = (b - a).normalized(), (d - b).normalized()
            nn = Vector((-e1.y, e1.x)) + Vector((-e2.y, e2.x)); nn = nn / max(nn.length_squared / 2, .5) if nn.length > 1e-5 else Vector((0, 0))
            inn.append(b + nn * c)
        y = depth / 2; rings = [(inn, -y), (O2, -y + c), (O2, y - c), (inn, y)]
        if BAJA and c <= .0065: rings = [(O2, -y), (O2, y)]
        V = [(p.x, h, p.y) for r, h in rings for p in r]; F, U, K = [], [], []; last = len(rings) - 1
        x0, x1, z0, z1 = min(p.x for p in O2), max(p.x for p in O2), min(p.y for p in O2), max(p.y for p in O2)
        uvp = (lambda p: ((p[0] - x0) / (x1 - x0), (p[2] - z0) / (z1 - z0))) if fit else (lambda p: ((p[0], p[2])[grain] / tile + ph[0], (p[2], p[0])[grain] / tile + ph[1]))
        F.append(list(range(n))); F.append([last * n + i for i in range(n)][::-1])
        for f in F: U.append([uvp(V[i]) for i in f]); K.append(t3)
        for r in range(last):
            for i in range(n):
                f = [r * n + i, (r + 1) * n + i, (r + 1) * n + (i + 1) % n, r * n + (i + 1) % n]; F.append(f)
                U.append([uvp(V[q]) if fit else (uvp(V[q])[0], uvp(V[q])[1] + V[q][1] / tile) for q in f]); K.append(tuple(x * (1 + wear) for x in t3) if r != 1 and last == 3 else t3)
        self._add(V, F, U, K, mat)

    def stone(self, center, size, mat="Piedra", c=0.02, rough=0.008, tone=1.0, vary=0.16, bulge=0.0):
        """A dressed block: chamfered and dented, each face a little grid."""
        if ESTILO == "B": c, rough, bulge = min(c * 1.7, min(size) * .35), rough * .45, bulge * 1.8
        cx, cy, cz = center; h = [s / 2 for s in size]; rng = self.rng; off = Vector([rng.uniform(0, 90) for _ in range(3)])
        t3 = self._tone(tone, vary); tile = tile_of(mat); ph = (rng.random(), rng.random()); idx, V, F, U, K = {}, [], [], [], []
        k = [max(1, min(4, round(s / 0.16))) for s in size] if not TOL else [max(1, min(2, round(s / .45))) for s in size] if MEDIA else [1, 1, 1]
        steps = [[-h[a], *[-h[a] + c + (2 * h[a] - 2 * c) * i / k[a] for i in range(k[a] + 1)], h[a]] for a in range(3)]

        def vert(i):
            if i in idx: return idx[i]
            p = Vector([steps[a][i[a]] for a in range(3)]); hit = [a for a in range(3) if i[a] in (0, len(steps[a]) - 1)]
            for a in range(3): # shell of a rounded box: only faces, their edges pulled in
                if len(hit) > 1 and a in hit: p[a] *= 1 - c * .42 * (len(hit) - 1) / h[a]
            d = rough * noise.noise(off + p * 9) + rough * .6 * noise.noise(off * 2 + p * 23)
            if bulge and len(hit) == 1: q = 1 - max(abs(p[a] / h[a]) for a in range(3) if a not in hit) ** 2; d += bulge * q
            for a in hit: p[a] += math.copysign(d, p[a])
            idx[i] = len(V); V.append(p + Vector((cx, cy, cz))); return idx[i]
        for a in range(3):
            b, e = (a + 1) % 3, (a + 2) % 3
            for side in (0, len(steps[a]) - 1):
                for i in range(len(steps[b]) - 1):
                    for j in range(len(steps[e]) - 1):
                        q = []
                        for bi, ei in ((i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)):
                            t = [0, 0, 0]; t[a], t[b], t[e] = side, bi, ei; q.append(vert(tuple(t)))
                        if side == 0: q = q[::-1]
                        F.append(q); U.append([(V[x][b] / tile + ph[0], V[x][e] / tile + ph[1]) for x in q])
                        rim = i in (0, len(steps[b]) - 2) or j in (0, len(steps[e]) - 2); K.append(tuple(x * 1.1 for x in t3) if rim else t3)
        self._add(V, F, U, K, mat)

    def sheet(self, fn, nu, nv, mat, thick=0.004, uv=None, tone=1.0, vary=0.03):
        """Cloth or paper: fn(u, v) gives the point; two faces and a rim. uv: (u0, v0, u1, v1) of the map."""
        G = [[Vector(fn(i / nu, j / nv)) for j in range(nv + 1)] for i in range(nu + 1)]; tile = tile_of(mat); t3 = self._tone(tone, vary)
        ph = (self.rng.random(), self.rng.random()); V, F, U, K = [], [], [], []; w = nv + 1; off = (nu + 1) * w
        L = (G[-1][0] - G[0][0]).length, (G[0][-1] - G[0][0]).length
        def nrm(i, j): return (G[min(i+1, nu)][j] - G[max(i-1, 0)][j]).cross(G[i][min(j+1, nv)] - G[i][max(j-1, 0)]).normalized()
        for s in (.5, -.5):
            for i in range(nu + 1):
                for j in range(nv + 1): V.append(G[i][j] + nrm(i, j) * thick * s)
        def tc(i, j):
            if uv: return (uv[0] + (uv[2] - uv[0]) * i / nu, uv[1] + (uv[3] - uv[1]) * j / nv)
            return (i / nu * L[0] / tile + ph[0], j / nv * L[1] / tile + ph[1])
        for i in range(nu):
            for j in range(nv):
                q = [(i, j), (i + 1, j), (i + 1, j + 1), (i, j + 1)]
                F.append([a * w + b for a, b in q]); U.append([tc(*x) for x in q]); K.append(t3)
                F.append([off + a * w + b for a, b in q[::-1]]); U.append([tc(*x) for x in q[::-1]]); K.append(tuple(x * .9 for x in t3))
        rim = [(i, 0) for i in range(nu)] + [(nu, j) for j in range(nv)] + [(i, nv) for i in range(nu, 0, -1)] + [(0, j) for j in range(nv, 0, -1)]
        for a, b in zip(rim, rim[1:] + rim[:1]):
            x, y = a[0] * w + a[1], b[0] * w + b[1]; F.append([x, off + x, off + y, y]); U.append([tc(*a), tc(*a), tc(*b), tc(*b)]); K.append(t3)
        self._add(V, F, U, K, mat)

    def text(self, s, size, depth, mat, m):
        """Carved letters standing out `depth` from the plane y = 0, middle at the origin, read from -Y."""
        cu = bpy.data.curves.new("t", "FONT"); cu.body, cu.size, cu.extrude, cu.align_x, cu.align_y = s, size, depth / 2, "CENTER", "CENTER"
        cu.bevel_depth, cu.bevel_resolution, cu.resolution_u = 0 if TOL else depth * .12, 0, 1 if TOL else 2
        cu.font = bpy.data.fonts.load("C:/Windows/Fonts/georgiab.ttf", check_existing=True)
        ob = bpy.data.objects.new("t", cu); me = bpy.data.meshes.new_from_object(ob)
        self.push(m @ rot("X", 90)); V = [v.co.copy() for v in me.vertices]; F = [list(p.vertices) for p in me.polygons]; tile = tile_of(mat)
        self._add(V, F, [[(V[i].x / tile, V[i].y / tile) for i in f] for f in F], [(1, 1, 1)] * len(F), mat); self.pop()
        bpy.data.objects.remove(ob); bpy.data.curves.remove(cu); bpy.data.meshes.remove(me)

    # small shared details
    def peg(self, p, axis, r=0.014, out=0.012, mat="RobleClaro"):
        """Oak pin whose head stands `out` of the surface at p; `axis` points outwards."""
        a = Vector(axis).normalized(); p = Vector(p); self.sweep([p - a * .03, p + a * out], (2 * r, 2 * r), mat, up=a.orthogonal(), n=8, c=.004, seg=0)

    def nail(self, p, axis, r=0.011, mat="Hierro"):
        a = Vector(axis).normalized(); q = a.to_track_quat("Z", "Y").to_matrix().to_4x4()
        self.lathe([(r, -.004), (r, .002), (r * .6, r * .55), (r * .1, r * .7)] if not TOL else [(r, -.003), (r * .7, r * .5), (r * .1, r * .7)] if MEDIA else [(r, -.002), (r * .35, r * .65)], mat, n=8 if not TOL else 6 if MEDIA else 5, m=Matrix.Translation(Vector(p)) @ q)

    def flame(self, p, h, r):
        """A tongue that leans and twists; the core sits inside, nearer the bottom."""
        lean = [self.rng.uniform(-.22, .22) * h for _ in range(4)]
        for mat, k in (("Llama", 1.0), ("LlamaClara", .56)):
            path, size = [], []
            for a, b in ((.35, 0), (.85, .10), (1, .24), (.86, .42), (.58, .60), (.32, .78), (.12, .92), (.03, 1)):
                w = math.sin(b * 5.2); path.append((p[0] + lean[0] * b * b + lean[1] * w * .32, p[1] + lean[2] * b * b + lean[3] * w * .32 - (.004 if k < 1 and h > .1 else 0), p[2] + h * b * k)); size.append((2 * r * k * a, 1.6 * r * k * a))
            self.sweep(path, size, mat, up=(0, 1, 0), n=8, seg=0, c=.0005, vary=0)

    def candle(self, p, h=0.14, r=0.018, lit=True):
        x, y, z = p; self.lathe([(r * 1.25, 0), (r * 1.1, .006), (r, .02), (r, h * .9), (r * .85, h), (r * .3, h - .004)], "Cera", n=12, m=at(x, y, z), wob=.2)
        self.sweep([(x, y, z + h - .010), (x, y, z + h + .016)], (.004, .004), "Carbon", up=(0, 1, 0), n=5, seg=0)
        if lit: self.flame((x, y, z + h + .006), .055, .013)

    def finish(self, collection=None, link=True):
        low = min(v.z for v in self.v)
        if abs(low) < .012:  # stands on the floor: the hewing never sinks a foot nor lifts it
            for v in self.v:
                if v.z < .0035: v.z = 0.0
        me = bpy.data.meshes.new(self.name); me.from_pydata([tuple(v) for v in self.v], [], self.f)
        for m in self.mats: me.materials.append(material(m))
        me.polygons.foreach_set("material_index", self.mi)
        uv = me.uv_layers.new(name="UVMap"); uv.data.foreach_set("uv", [x for f in self.uv for t in f for x in t])
        ca = me.color_attributes.new("Tono", "BYTE_COLOR", "CORNER")
        ca.data.foreach_set("color", [x for f, c in zip(self.f, self.col) for _ in f for x in (min(c[0] * .72, 1), min(c[1] * .72, 1), min(c[2] * .72, 1), 1)])
        me.polygons.foreach_set("use_smooth", [True] * len(me.polygons)); me.set_sharp_from_angle(angle=math.radians(52)); me.validate(); me.update()
        ob = bpy.data.objects.new(self.name, me)
        w = ob.modifiers.new("Normales", "WEIGHTED_NORMAL"); w.keep_sharp = True; w.weight = 60
        ob["piezas"] = [f"{a}|{b}|{c}" for a, b, c in self.parts]; ob["luces"] = [list(map(float, (*p, w_, r))) for p, w_, r in self.lights]
        if link: (collection or bpy.context.scene.collection).objects.link(ob)
        return ob
