"""Evens the colour where the man's torso meets his thighs in humano_m_piel.png: the torso's edge was redder than the
thigh's, a tan line under any underwear. Run in Blender, it reads the seam from the body mesh:

    blender --background --factory-startup --python herramientas/piel_costura_cadera.py
"""
import collections
import os

import bpy
import numpy as np

ROOT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Juego", "Assets", "Resources", "Personajes")
FBX, TEX = os.path.join(ROOT, "humano_m.fbx"), os.path.join(ROOT, "texturas_m", "humano_m_piel.png")
FADE = 0.10            # m over the seam where the correction dies out
PAD = 14               # pixels painted over the island's edge
ZONE = (0.80, 1.02)    # m: heights that can hold the seam

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=FBX)
body = max((o for o in bpy.data.objects if o.type == "MESH"), key=lambda o: len(o.data.vertices))
mesh, world = body.data, body.matrix_world
mesh.calc_loop_triangles()
uv = np.array([d.uv[:] for d in mesh.uv_layers[0].data])
pos = np.array([(world @ v.co)[:] for v in mesh.vertices])
skin = [i for i, m in enumerate(mesh.materials) if "Body_00_SKIN" in m.name]
img = bpy.data.images.load(TEX)
w, h = img.size
px = np.array(img.pixels[:], dtype=np.float32).reshape(h, w, 4)


def sample(q):
    x, y = np.clip((q * (w, h)).astype(int), 0, (w - 1, h - 1))
    r = 3
    return px[max(0, y - r):y + r + 1, max(0, x - r):x + r + 1, :3].reshape(-1, 3).mean(0)


# UV islands by union-find over the triangles' UV corners
parent = {}


def find(a):
    while parent.setdefault(a, a) != a:
        parent[a] = parent[parent[a]]
        a = parent[a]
    return a


key = lambda l: (round(uv[l][0], 5), round(uv[l][1], 5))
tris = [t for t in mesh.loop_triangles if t.material_index in skin]
for t in tris:
    a = find(key(t.loops[0]))
    for l in t.loops[1:]:
        parent[find(key(l))] = a
torso = collections.Counter(find(key(t.loops[0])) for t in tris if abs(pos[list(t.vertices)].mean(0)[0]) < 0.05
                            and 1.05 < pos[list(t.vertices)].mean(0)[2] < 1.30).most_common(1)[0][0]
at = collections.defaultdict(dict)  # position -> island -> uv
for t in tris:
    for l, v in zip(t.loops, t.vertices):
        if ZONE[0] < pos[v][2] < ZONE[1]:
            at[tuple(np.round(pos[v], 4))][find(key(l))] = uv[l]
seam, delta = [], []
for p, sides in at.items():
    if torso in sides and len(sides) > 1:
        other = next(q for i, q in sides.items() if i != torso)
        seam.append(p)
        delta.append(sample(other) - sample(sides[torso]))
seam, delta = np.array(seam), np.array(delta)
print("COSTURA", len(seam), "z %.3f..%.3f" % (seam[:, 2].min(), seam[:, 2].max()), "salto antes", np.abs(delta).mean(0).round(3), "max", np.abs(delta).max(0).round(3))

out, done = px.copy(), np.zeros((h, w), bool)
for grow, t in [(g, t) for g in (0.5, PAD) for t in tris]:  # the triangles, then over their edge: mipmaps mix it in
    if find(key(t.loops[0])) != torso:
        continue
    P, Q = pos[list(t.vertices)], uv[list(t.loops)] * (w, h)
    if P[:, 2].min() > seam[:, 2].max() + FADE:
        continue
    lo, hi = np.floor(Q.min(0)).astype(int) - PAD, np.ceil(Q.max(0)).astype(int) + PAD
    xs, ys = np.meshgrid(np.arange(max(lo[0], 0), min(hi[0], w)), np.arange(max(lo[1], 0), min(hi[1], h)))
    m = np.array([Q[1] - Q[0], Q[2] - Q[0]]).T
    if abs(np.linalg.det(m)) < 1e-9:
        continue
    b = np.linalg.solve(m, np.stack([xs.ravel() + 0.5 - Q[0][0], ys.ravel() + 0.5 - Q[0][1]]))
    pad = grow / max(np.sqrt(abs(np.linalg.det(m))), 1e-6)
    ok = (b[0] >= -pad) & (b[1] >= -pad) & (b.sum(0) <= 1 + pad)
    x, y, b = xs.ravel()[ok], ys.ravel()[ok], b[:, ok]
    fresh = ~done[y, x]
    x, y, b = x[fresh], y[fresh], b[:, fresh]
    if not len(x):
        continue
    at3 = P[0] + b[0][:, None] * (P[1] - P[0]) + b[1][:, None] * (P[2] - P[0])
    d = np.linalg.norm(at3[:, None] - seam[None], axis=2)
    near = np.exp(-((d - d.min(1, keepdims=True)) / 0.03))  # the nearest stretch of the seam
    fix = (near[..., None] * delta[None]).sum(1) / near.sum(1)[:, None]
    f = np.clip(1 - d.min(1) / FADE, 0, 1)
    out[y, x, :3] = np.clip(px[y, x, :3] + fix * (f * f * (3 - 2 * f))[:, None], 0, 1)
    done[y, x] = True
px = out
after = [sample(next(q for i, q in s.items() if i != torso)) - sample(s[torso]) for s in at.values() if torso in s and len(s) > 1]
print("COSTURA salto despues", np.abs(after).mean(0).round(3), "pixeles", int(done.sum()))
img.pixels = out.ravel().tolist()
img.filepath_raw, img.file_format = TEX, "PNG"
img.save()
