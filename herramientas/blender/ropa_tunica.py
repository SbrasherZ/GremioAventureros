"""The guild master's work tunic (also the highway bandits'), rebuilt on uniforme_arriba.py's shell (author 2026-12-27: «se
ve fea la ropa»). Replaces ropa_tunica_trabajo.py's hoodie: its armpits folded over themselves and its belt was a tape.

    blender --background --factory-startup --python ropa_tunica.py -- [hombre] [rapido]

One cloth from the neck to the wrists and the hip, drawn in by the belt, with bands at neck, cuffs and hem, a short buttoned
placket, belt with a framed buckle and two flap pouches. The map is a tileable grey linen the game dyes.
Out: salida/Armaduras/tunica_trabajo_{f,m}.blend and its maps.
"""
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Vector  # noqa: E402

import adornos as ad  # noqa: E402
import armadura_peto_placas as pp  # noqa: E402
import armadura_pesada as ap  # noqa: E402
import armadura_tela as at  # noqa: E402
import femenina_venda as fvd  # noqa: E402
import personajes_galeria as pg  # noqa: E402
import tela_base as tb  # noqa: E402
import uniforme_arriba as ua  # noqa: E402
import uniforme_camisa as uc  # noqa: E402

MALE, ZK, XK, AX, ss, unit = ua.MALE, ua.ZK, ua.XK, ua.AX, ua.ss, ua.unit
NAME = "tunica_trabajo_" + ua.SX
MAT = "ropa_tunica_trabajo"
COLOUR = (0.20, 0.30, 0.55)     # sRGB, only for the sheets: the game dyes the grey map (GarmentStyles)
BELT_Z = 1.050 if not MALE else 1.075
BELT = dict(h=0.040, t=0.0045, gap=0.0015, n=112)
CINCH = dict(half=0.024, up=0.030, down=0.026, off=0.006)       # m: the cloth on the body under the belt, and its way out
CUFF, NECKBAND, HEMBAND = 0.046, 0.020, 0.026
OPEN = 0.075            # m of placket down from the neck
ua.BOTTOM = "uniforme_pantalon_m" if MALE else "pantalon_corto_f"
ua.HEM = dict(z=0.893 if not MALE else 0.952, over=0.0055)
ua.EASE, ua.LOOSE, ua.CENIDO = 0.005, 0.007, 0.50 if not MALE else 0.2
ua.CROP = (ua.HEM["z"] - 0.02, 1.445 * ZK, 0.80)
ua.BUST_LOW = BELT_Z - 0.005
NECK_HOLE = dict(y=0.004, x=0.077, front=0.072, back=0.078, over=1.30) if not MALE else dict(y=0.000, x=0.086, front=0.060, back=0.088, over=1.35)
ua.SLEEVE = dict(hem=1.9, ease=(0.003, 0.006), cuff=CUFF)       # hem: set from the wrist in build()


def neck_field(P):
    """An oval seen from above (a plane through the slope of the shoulders gave the edge a notch by each side)."""
    n = NECK_HOLE
    y = P[:, 1] - n["y"]
    e = np.sqrt((P[:, 0] / n["x"]) ** 2 + (y / np.where(y < 0, n["front"], n["back"])) ** 2) - 1
    return np.where(P[:, 2] > n["over"], e * n["x"], 1.0)


class Shell(ua.Shell):
    def __init__(self, *a):
        super().__init__(*a)
        # near the trousers, their weights: a raised thigh took them out through the hem
        with bpy.data.libraries.load(os.path.join(ap.OUT, ua.BOTTOM + ".blend")) as (_, dst):
            dst.objects = [ua.BOTTOM]
        o = dst.objects[0]
        o.data.calc_loop_triangles()
        T = np.array([t.vertices[:] for t in o.data.loop_triangles])
        P = np.array([k.co for k in o.data.shape_keys.key_blocks[0].data])
        W = np.zeros((len(P), len(self.skin.names)))
        ix = {g.index: self.skin.names.index(g.name) for g in o.vertex_groups if g.name in self.skin.names}
        for v in o.data.vertices:
            for g in v.groups:
                if g.group in ix:
                    W[v.index, ix[g.group]] = g.weight
        h = np.where(self.G[:, 2] < self.top + 0.03, 1 - ss(self.top - 0.09, self.top - 0.02, self.G[:, 2]), 0)
        m = np.where(h > 0)[0]
        tri, b, _ = tb.bary_bind(self.G[m], P, T)
        w = (W[tri] * b[:, :, None]).sum(1)
        self.W[m] = self.W[m] * (1 - h[m, None]) + h[m, None] * w / np.maximum(w.sum(1), 1e-9)[:, None]
        self.W = self.g.smooth(self.W, 3)
        bpy.data.objects.remove(o)

    def over_bottom(self, G):
        """The sleeves' fullness, gathered into the cuffs, and the waist drawn in by the belt; then over the trousers."""
        end = ua.SLEEVE["hem"] * self.L - self.s        # m to the wrist
        full = (0.013 * ss(0.02, 0.16, self.s) * ss(CUFF - 0.006, CUFF + 0.050, end)) * self.on_arm
        full = full + 0.007 * np.exp(-((end - CUFF - 0.022) / 0.016) ** 2) * self.on_arm
        sag = 0.7 + 0.5 * np.clip(-self.rad[:, 2], -1, 1)       # it hangs under the arm
        G = G + self.rad * (full * sag)[:, None]
        R = fvd.section_map(self.skin.P, self.keep, self.zs, self.ts, self.bE)
        R[~np.isfinite(R)] = 0
        for _ in range(12):
            R = np.maximum(R, 0.5 * R + 0.25 * (np.roll(R, 1, 1) + np.roll(R, -1, 1)))
        z = G[:, 2] - BELT_Z
        w = np.exp(-(np.maximum(0, z - CINCH["half"]) / CINCH["up"]) ** 2) * np.exp(-(np.maximum(0, -z - CINCH["half"]) / CINCH["down"]) ** 2)
        w = w * (1 - ss(0.1, 0.4, self.armw))
        r = np.linalg.norm(G[:, :2] - AX, axis=1)
        new = r * (1 - w) + np.minimum(r, self.look(R, G[:, 2]) + CINCH["off"]) * w
        # it blouses over the belt, more on some sides
        n1 = 0.65 + 0.35 * np.sin(3 * self.t + 0.7) * np.sin(2 * self.t + 2.0)
        new += (1 - ss(0.1, 0.4, self.armw)) * n1 * (0.010 * np.exp(-((z - 0.047) / 0.017) ** 2) + 0.004 * np.exp(-((z + 0.046) / 0.018) ** 2))
        G = G.copy()
        G[:, :2] = AX + (G[:, :2] - AX) * (new / r)[:, None]
        return super().over_bottom(self.g.smooth(G, 2))


def gathers(sh):
    """Folds running out of the belt up and down, and out of the cuffs up the sleeve (m)."""
    rng = np.random.default_rng(11)
    z = sh.G[:, 2] - BELT_Z
    h = np.zeros(len(z))
    for up in (True, False):
        n = 30
        th = np.linspace(-math.pi, math.pi, n, endpoint=False) + rng.uniform(-0.05, 0.05, n)
        for a in th:
            ln = rng.uniform(0.035, 0.085) if up else rng.uniform(0.03, 0.10)
            lean = rng.uniform(-0.9, 0.9)
            d = (sh.t - a - lean * z + math.pi) % (2 * math.pi) - math.pi
            u = z if up else -z
            f = ss(0.008, 0.026, u) * np.exp(-(np.maximum(0, u - 0.03) / ln) ** 2)
            h = np.maximum(h, rng.uniform(0.0065, 0.0115) * np.exp(-(d / 0.060) ** 2) * f)
    h *= 1 - ss(0.1, 0.4, sh.armw)
    end = ua.SLEEVE["hem"] * sh.L - sh.s
    for a in np.linspace(-math.pi, math.pi, 12, endpoint=False) + rng.uniform(-0.1, 0.1, 12):
        d = (sh.phi - a - rng.uniform(-3, 3) * (end - CUFF) + math.pi) % (2 * math.pi) - math.pi
        f = ss(CUFF - 0.004, CUFF + 0.014, end) * np.exp(-(np.maximum(0, end - CUFF - 0.015) / rng.uniform(0.02, 0.05)) ** 2)
        h = np.maximum(h, rng.uniform(0.0050, 0.0085) * np.exp(-(d / 0.16) ** 2) * f * sh.on_arm)
    # the elbow: short crescents on its inner side and round it
    for c, a, amp in ((-0.030, 0.0, 0.0055), (0.0, 0.25, 0.0065), (0.032, -0.1, 0.0050), (0.060, 0.5, 0.0035), (-0.062, -0.5, 0.0035)):
        d = (sh.phi - a + math.pi) % (2 * math.pi) - math.pi
        line = sh.s - sh.L - c - 0.012 * d
        h = np.maximum(h, amp * np.exp(-(line / np.where(line > 0, 0.013, 0.008)) ** 2) * np.exp(-(d / 1.1) ** 2) * sh.on_arm)
    return h


def cloth_maps():
    """2K grey linen, tileable: the game multiplies it by the garment's colour."""
    mat = pp.pbr_mat(MAT, dict(at.DECOR_BORDE, emit=0.0, col=(0.80, 0.80, 0.80), src="rough_linen", rep=5.0, nor=1.2, mix=0.55, grain=2.0,
                               rough=(0.70, 0.95)), sheen=0.15)
    return dyed(mat, COLOUR)


def dyed(mat, colour):
    """The dye, only for the sheets (the game multiplies the grey map itself)."""
    nt = mat.node_tree
    bsdf = next(n for n in nt.nodes if n.type == "BSDF_PRINCIPLED")
    src = bsdf.inputs["Base Color"].links[0].from_socket
    mul = nt.nodes.new("ShaderNodeVectorMath")
    mul.operation = "MULTIPLY"
    mul.inputs[1].default_value = [((c + 0.055) / 1.055) ** 2.4 / 0.6 for c in colour]
    nt.links.new(src, mul.inputs[0])
    nt.links.new(mul.outputs[0], bsdf.inputs["Base Color"])
    return mat


def rounded(w, h, d, n=5, r=0.35):
    """A soft box: a superellipse grid front, w x h wide, d deep. x across, y out (0 at the back), z up."""
    u = np.linspace(-1, 1, 13)
    X, Z = np.meshgrid(u, u)
    k = 1 - 0.13 * (X ** 4) * (Z ** 4)
    prof = (1 - np.abs(X) ** 6) ** 0.45 * (1 - np.abs(Z) ** 6) ** 0.45
    V = np.column_stack([(X * k).ravel() * w / 2, prof.ravel() * d, (Z * k).ravel() * h / 2])
    F = ua.grid_faces(13, 13, False)
    return V, F


def ring_tube(path, w, h):
    """A closed bar along `path` (n x 3, in the xz plane), w wide in the plane and h out of it (y)."""
    n = len(path)
    t = unit(np.roll(path, -1, 0) - np.roll(path, 1, 0))
    s = np.column_stack([t[:, 2], np.zeros(n), -t[:, 0]])
    rows = [path + s * w / 2 * a + np.array([0, 1.0, 0]) * h * b for a, b in ((-1, 0), (-1, .6), (-.6, 1), (.6, 1), (1, .6), (1, 0))]
    return np.vstack(rows), ua.grid_faces(6, n, True)


def rect(w, h, r, n=8):
    P = []
    for cx, cz, a0 in ((1, 1, 0), (-1, 1, 90), (-1, -1, 180), (1, -1, 270)):
        for a in np.radians(np.linspace(a0, a0 + 90, n)):
            P.append((cx * (w / 2 - r) + r * math.cos(a), 0, cz * (h / 2 - r) + r * math.sin(a)))
    return np.array(P)


def belt_parts(cloth):
    """(at, W, F, material, uv) of the belt, its buckle and its two pouches; the belt bridges the cloth's hollows."""
    n = BELT["n"]
    th = np.linspace(-math.pi, math.pi, n, endpoint=False)
    way = np.column_stack([np.sin(th), -np.cos(th), np.zeros(n)])
    r = np.zeros(n)
    for dz in np.linspace(-0.45, 0.45, 5) * BELT["h"]:
        o = np.array([AX[0], AX[1], BELT_Z + dz])
        for i in range(n):
            hit = cloth.bvh.ray_cast(Vector(o + way[i] * 0.45), Vector(-way[i]), 0.45)
            for _ in range(3):      # past a sleeve
                if hit[0] is None or abs(hit[0].x) < 0.20:
                    break
                hit = cloth.bvh.ray_cast(hit[0] - Vector(way[i]) * 1e-3, Vector(-way[i]), 0.45)
            if hit[0] is not None:
                r[i] = max(r[i], np.linalg.norm(np.array(hit[0]) - o))
    for _ in range(25):     # taut
        r = np.maximum(r, 0.5 * (np.roll(r, 1) + np.roll(r, -1)))
    r = np.convolve(np.r_[r[-4:], r, r[:4]], np.ones(5) / 5, "same")[4:-4] + BELT["gap"]
    h, t = BELT["h"], BELT["t"]
    prof = [(-.5, 0), (-.5, .55), (-.46, .92), (-.40, 1.0), (-.37, .72), (-.34, 1.0), (0, 1.12), (.34, 1.0), (.37, .72), (.40, 1.0), (.46, .92), (.5, .55), (.5, 0)]
    c = np.array([AX[0], AX[1], BELT_Z])
    rows = [c + way * (r + t * b)[:, None] + np.array([0, 0, h * a]) for a, b in prof]
    V, F = np.vstack(rows), ua.grid_faces(len(prof), n, True)
    ring = c + way * r[:, None]
    mv, W = ua.follow(cloth, ring)
    P0 = mv("Basis")
    at_ = lambda key: V + np.tile(mv(key) - P0, (len(prof), 1))  # noqa: E731
    f0 = F[n * 6]
    if np.cross(V[f0[1]] - V[f0[0]], V[f0[2]] - V[f0[0]]) @ way[0] < 0:
        F = F[:, ::-1]
    L = np.concatenate([[0], np.cumsum(np.linalg.norm(np.diff(ring, axis=0), axis=1))])
    uv = np.column_stack([np.tile(L, len(prof)), np.repeat([a * h for a, _ in prof], n)])
    U = uv[F]
    U[..., 0] = np.where((U[..., 0].max(1) - U[..., 0].min(1) > 0.3)[:, None] & (U[..., 0] < 0.3), U[..., 0] + L[-1], U[..., 0])
    out = [(at_, np.tile(W, (len(prof), 1)), F, 2, U)]

    def tilt(V, a, z):
        """Leaned back on the hip under the belt."""
        o = np.array([AX[0], AX[1], BELT_Z - 0.090])
        w = np.array([math.sin(a), -math.cos(a), 0])
        hit = cloth.bvh.ray_cast(Vector(o + w * 0.24), Vector(-w), 0.24)[0]
        low = np.linalg.norm(np.array(hit) - o) - np.interp(a, th, r, period=2 * math.pi)
        V = V.copy()
        V[:, 1] += np.maximum(0, low + 0.002) * ss(0.005, 0.090, -(V[:, 2] + z))
        return V

    def hang(V, F, ang_, z, mat, lift):
        """A part of local points (x across, y out, z up) at that angle of the belt."""
        i = np.interp(ang_, th, np.arange(n), period=2 * math.pi)
        rr = np.interp(ang_, th, r, period=2 * math.pi) + lift
        o = np.array([math.sin(ang_), -math.cos(ang_), 0])
        s = np.array([math.cos(ang_), math.sin(ang_), 0])
        Q = c + o * rr + V[:, :1] * s + V[:, 1:2] * o + V[:, 2:] * [0, 0, 1.0] + np.array([0, 0, z])
        F = np.asarray(F)
        k = int(round(i)) % n
        nrm = np.cross(Q[F[:, 1]] - Q[F[:, 0]], Q[F[:, 2]] - Q[F[:, 0]])
        if (nrm * (Q[F].mean(1) - (c + o * rr + [0, 0, z]) + o * 0.02)).sum() < 0:
            F = F[:, ::-1]
        out.append((lambda key: Q + (mv(key) - P0)[k], np.tile(W[k], (len(Q), 1)), F, mat, V[:, [0, 2]][F]))

    # buckle: a frame, its tongue, and the belt's end through a keeper
    V1, F1 = ring_tube(rect(0.046, 0.052, 0.008), 0.0065, 0.0055)
    hang(V1, F1, 0.0, 0, 3, t * 0.7)
    V1, F1 = rounded(0.030, 0.0045, 0.0040)
    hang(V1 + [0.006, 0, 0], F1, 0.0, 0, 3, t * 1.25)
    V1, F1 = rounded(0.010, h * 1.13, 0.0035)
    hang(V1, F1, 0.38, 0, 2, t * 0.8)
    for a in (2.35, -2.35):
        V1, F1 = rounded(0.074, 0.086, 0.030)
        hang(tilt(V1, a, -0.050), F1, a, -0.050, 2, t * 0.3)
        V1, F1 = rounded(0.080, 0.050, 0.0345)     # the flap
        V1[:, 2] -= 0.010 * (1 - (V1[:, 0] / 0.040) ** 2) * (V1[:, 2] < 0)
        hang(tilt(V1, a, -0.028), F1, a, -0.028, 2, t * 0.3)
        V1, F1 = rounded(0.012, 0.012, 0.004)
        hang(tilt(V1, a, -0.046), F1, a, -0.046, 3, t * 0.3 + 0.0325)
        for dx in (-0.024, 0.024):      # loops over the belt
            V1, F1 = rounded(0.012, h * 1.16, 0.0035)
            hang(V1 + [dx, 0, 0], F1, a, 0, 2, t * 0.75)
    return out


def build():
    if MALE:
        tb.use_male()
    body, rig = pg.open_sex(ua.SX)
    skin = uc.Skin(body, rig)
    A, E, H = skin.joint("LeftUpperArm"), skin.joint("LeftLowerArm"), skin.joint("LeftHand")
    ua.SLEEVE["hem"] = (H - A) @ unit(E - A) / np.linalg.norm(E - A) - 0.01
    ua.CROP = (*ua.CROP[:2], abs(H[0]) + 0.03)
    names = [k.name for k in body.data.shape_keys.key_blocks[1:] if k.name not in ("Bust_Big", "Bust_Lift") and not k.name.startswith("Pezon")]
    if ua.FAST:
        names = [n for n in names if n in ("Bust_Small", "Bust_15", "Bust_35", "Bust_55", "Bust_75", "Bust_Max", "Weight_Heavy")]
    sh = Shell(body, rig, skin)
    print("lamina: %d vertices" % len(sh.G))
    fv, fa = ua.folds(sh)
    # the uniform's sleeve folds are drawn to a short sleeve: here only the gathers, plus its folds of the chest and back
    keep = 1 - np.exp(-((sh.G[:, 2] - BELT_Z) / 0.055) ** 2)
    band_ = np.exp(-(np.maximum(0, np.abs(sh.G[:, 2] - BELT_Z) - 0.014) / 0.010) ** 2) * (1 - ss(0.1, 0.4, sh.armw))
    fold = sh.g.smooth(np.maximum(np.maximum(fv * keep, fa * 1.1), gathers(sh)), 1) * (1 - band_)
    end = ua.SLEEVE["hem"] * sh.L - sh.s
    phi = np.minimum(np.minimum(neck_field(sh.G), sh.G[:, 2] - ua.HEM["z"]), end)
    cv = ua.Cut(sh.T, phi, whole=True)
    h = cv(fold)
    at_ = lambda key: (lambda PN: (cv(PN[0]) + unit(cv(PN[1])) * h[:, None], unit(cv(PN[1]))))(sh.at(key))  # noqa: E731
    cloth = ua.Layer(cv.T, at_, cv(sh.W))
    g = ua.Garment(skin)
    P = cloth.P
    g.add(lambda key: at_(key)[0], cloth.W, cloth.T, 0, ua.flat_uv(P, cloth.T, P[:, 1] - 0.036), None)
    near = lambda C: np.array([cloth.N[cloth.T[cloth.bvh.find_nearest(Vector(c))[2]][0]] for c in C])  # noqa: E731
    C = skin.P[skin.T].mean(1)      # the armpit's own skin in the cloth, as the uniform's
    pit = np.linalg.norm(C * np.column_stack([np.sign(C[:, 0]), np.ones((len(C), 2))]) - ua.PIT, axis=1) < 0.05 * XK
    used = np.unique(skin.T[pit])
    pu = tb.vnormals(skin.P, skin.T)[used] * 0.0012
    PF = np.searchsorted(used, skin.T[pit])
    g.add(lambda key: skin.at(key)[used] + pu, skin.W[used], PF, 0, skin.P[used][:, [1, 2]][PF], None)
    top = None
    for lp in ua.edge_loops(cloth.T):
        if len(lp) < 12:
            print("borde suelto: %d puntos" % len(lp))
            continue
        c = P[lp].mean(0)
        kind = "puno" if abs(c[0]) > 0.2 else "ruedo" if c[2] < 1.2 * ZK else "cuello"
        wd, th = dict(puno=(CUFF, 0.0024), ruedo=(HEMBAND, 0.0018), cuello=(NECKBAND, 0.0024))[kind]
        res = ua.band(cloth, lp, wd, th, turn=0.012, rounds=8)
        g.strip(res, 0, near)
        if kind == "cuello":
            top = P[lp][:, 2].min()
        print("banda %s: %.0f cm" % (kind, res[3][1] * 100))
    z1 = top + 0.002
    pl = ua.placket(cloth, z1 - OPEN, z1)
    lift = 0.0016
    g.add(lambda key: pl[0](key) + [0, -lift, 0], pl[1], pl[2], 0, pl[3], np.tile([0, -1.0, 0], (len(pl[2]), 1)))
    for b in (z1 - 0.014, z1 - 0.036, z1 - 0.058):
        bt = ua.button(cloth, b, 0.0055)
        g.add((lambda f: lambda key: f(key) + [0, -lift - 0.0012, 0])(bt[0]), bt[1], bt[2], 2, bt[3])
    for p in belt_parts(cloth):
        g.add(*p)
    mats = [cloth_maps(), None, ad.leather_mat(), pp.soft_mat("acero")]
    # Garment keeps the uniform's numbering: no material in slot 1
    for i, p in enumerate(g.parts):
        g.parts[i] = (*p[:3], {0: 0, 2: 1, 3: 2}[p[3]], p[4])
    ob = g.build(NAME, rig, names, [m for m in mats if m])
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ap.OUT, NAME + ".blend"))
    return ob


if __name__ == "__main__":
    sys.stdout.reconfigure(line_buffering=True)
    build()
