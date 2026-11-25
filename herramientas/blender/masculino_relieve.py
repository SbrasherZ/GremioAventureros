"""Pectoral shape taken from a 3D reference (Blender Studio Human Base Meshes, CC0, reference only).

    blender --background --factory-startup --disable-autoexec --python masculino_relieve.py

The author's idea: put a well made muscular body next to ours and imitate it in 3D. A first try moved the whole
relief of the realistic male's torso onto ours (a high-pass of its front surface): the abs came out noisy and the
edges tore. What the reference does better than the formulas is the pec: a soft mound with a lower fold. So only the
pec is taken from it (denoised, against a 5 cm blur so the mound stays), and the abs stay the solid blocks of
masculino_musculo.py. The map goes to salida/madura/pec_map.npz and masculino_musculo.py reads it (key Pec_Ref).
The reference body is scaled 1.065 (its height 1.69 -> our 1.80), centred on x; its front plane is deeper than ours:
only the relief, never the depth, is used. Nothing of the reference is exported or shipped.
"""
import os
import sys

import bpy
import numpy as np

DIR = os.path.dirname(os.path.abspath(__file__))
REF = os.path.join(DIR, "descargas", "human_base_meshes", "contenido", "human-base-meshes-bundle-v1.4.1",
                   "human_base_meshes_bundle.blend")
OUT = os.path.join(DIR, "salida", "madura", "pec_map.npz")
SCALE = 1.065
CELL = 0.003
X0, X1, Z0, Z1 = -0.22, 0.22, 0.95, 1.46
BLUR_BASE = 0.050        # m: the mound is what rises over this blur
DENOISE = 1.5            # cells: the reference mesh steps (3 mm) show as grain in the depth map
CLIP = 0.03


def sm(t):
    t = np.clip(t, 0, 1)
    return t * t * (3 - 2 * t)


def blur(a, sig, mode="constant"):
    k = int(sig * 3)
    t = np.arange(-k, k + 1)
    g = np.exp(-0.5 * (t / sig) ** 2)
    g /= g.sum()
    for ax in (1, 0):
        a = np.apply_along_axis(lambda r: np.convolve(np.pad(r, k, mode=mode), g, mode="valid"), ax, a)
    return a


def extract():
    bpy.ops.wm.open_mainfile(filepath=REF)
    ob = bpy.data.objects["GEO-body_male_realistic"]
    for m in ob.modifiers:
        if m.type == "MULTIRES":
            m.levels = 2
    dg = bpy.context.evaluated_depsgraph_get()
    me = bpy.data.meshes.new_from_object(ob.evaluated_get(dg), depsgraph=dg)
    P = np.array([ob.matrix_world @ v.co for v in me.vertices])
    P[:, 0] -= (P[:, 0].min() + P[:, 0].max()) / 2
    P *= SCALE
    x, y, z = P.T
    nx, nz = int((X1 - X0) / CELL) + 1, int((Z1 - Z0) / CELL) + 1
    keep = (np.abs(x) < np.where(z > 1.15, 0.19, 0.22)) & (z >= Z0) & (z <= Z1) & (y < 0.0)     # arms excluded
    ix, iz = ((x[keep] - X0) / CELL).astype(int), ((z[keep] - Z0) / CELL).astype(int)
    D = np.full((nz, nx), 9.0)
    np.minimum.at(D, (iz, ix), y[keep])
    for _ in range(4):
        pad = np.pad(D, 1, constant_values=9.0)
        nb = np.minimum.reduce([pad[:-2, 1:-1], pad[2:, 1:-1], pad[1:-1, :-2], pad[1:-1, 2:]])
        fill = (D > 8) & (nb < 8)
        D[fill] = nb[fill]
    mask = (D < 8).astype(float)
    Dm = blur(np.where(mask > 0, D, 0), DENOISE) / np.maximum(blur(mask, DENOISE), 1e-6)
    base = blur(np.where(mask > 0, Dm, 0), BLUR_BASE / CELL) / np.maximum(blur(mask, BLUR_BASE / CELL), 1e-6)
    rel = np.where(mask > 0, -(Dm - base), 0.0)           # + = toward the viewer (the front is -y)
    XX, ZZ = np.meshgrid(X0 + np.arange(nx) * CELL, Z0 + np.arange(nz) * CELL)
    win = sm((ZZ - 1.225) / 0.035) * (1 - sm((ZZ - 1.42) / 0.04)) * (1 - sm((np.abs(XX) - 0.10) / 0.05))
    er = mask.copy()
    for _ in range(5):
        p = np.pad(er, 1)
        er = np.minimum.reduce([p[1:-1, 1:-1], p[:-2, 1:-1], p[2:, 1:-1], p[1:-1, :-2], p[1:-1, 2:]])
    pec = np.clip(rel, -CLIP, CLIP) * win * er
    cleft = np.exp(-0.5 * (XX / 0.006) ** 2) * sm((ZZ - 1.24) / 0.03) * (1 - sm((ZZ - 1.40) / 0.03))   # the sternal cleft
    pec = pec - 0.007 * cleft
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    np.savez(OUT, pec=pec, X0=X0, Z0=Z0, CELL=CELL)
    print("@@ pec map %s, relief mm min %.1f max %.1f" % (pec.shape, pec.min() * 1000, pec.max() * 1000))


if __name__ == "__main__":
    extract()
