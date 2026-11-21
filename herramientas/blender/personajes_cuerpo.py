"""Parametric geometry of the base human bodies (imported by personajes.py).

Anime-idealized but anatomical: the body is lofted rings (torso, legs, arms,
head) with anatomy added as smooth displacement fields; fingers, eyes, lash
lines, brows and ears are small pieces of the same mesh. One topology for
both sexes: build(P("m")) and build(P("f")) give the same vertex count and
order, only positions differ. All lengths are male units (1.80 m); the female
build is scaled at the end.
"""
import math

from mathutils import Vector
from mathutils.bvhtree import BVHTree

NT = 28            # verts around the torso and neck
NL = NT // 2 + 2   # verts around a leg: half torso ring + crotch vertex
NA = 12            # verts around an arm
NP = 10            # verts around the palm
NH = 48            # verts around the head
MATS = ["piel", "ropa_interior", "labios", "ojos_blanco", "ojos_iris", "ojos_pupila", "cejas"]

# ------------------------------------------------------------------ params

SEXES = {
    "m": dict(height=1.80, sh_w=1.0, rib_w=1.0, waist_w=1.0, waist_d=1.0, hip_w=1.0,
              hip_d=1.0, glute=1.0, pecs=1.0, bust=0.0, bulge=1.0, arm_r=1.0,
              arm_dx=0.0, hand=1.0, leg_x=1.0, thigh_r=1.0, calf_r=1.0, foot=0.95,
              thigh_in=1.0, foot_w=1.0,
              neck_r=1.0, trap=1.0, jaw_w=1.0, chin=1.0, brow=1.0, nose=1.0,
              lips=1.0, cheek=1.0, eye=1.0, eye_h=1.0, brow_h=1.0, lash=1.0,
              soft=0.0, adam=1.0, base={}, under="boxer"),
    "f": dict(height=1.70, sh_w=0.83, rib_w=0.86, waist_w=0.76, waist_d=0.90, hip_w=1.18,
              hip_d=1.12, glute=1.40, pecs=0.0, bust=1.0, bulge=0.0, arm_r=0.80,
              arm_dx=-0.024, hand=0.88, leg_x=1.08, thigh_r=1.02, calf_r=0.90, foot=0.86,
              thigh_in=0.86, foot_w=0.88,
              neck_r=0.86, trap=0.72, jaw_w=0.88, chin=0.6, brow=0.3, nose=0.7,
              lips=1.25, cheek=1.15, eye=1.08, eye_h=1.15, brow_h=0.75, lash=1.7,
              soft=1.0, adam=0.0, base={}, under="briefs"),
}

KNOBS = ["weight", "muscle", "shoulders", "hips", "chest", "belly", "round",
         "long", "jaw", "chin_l", "cheekb", "nose_l", "nose_w", "eyes_big",
         "eyes_apart", "eyes_tilt", "lips_full", "ears"]

# Shape key name -> knob values at 100 %.
KEYS = [
    ("Weight_Thin", {"weight": -1}), ("Weight_Heavy", {"weight": 1}),
    ("Muscle", {"muscle": 1}), ("Shoulders_Wide", {"shoulders": 1}),
    ("Hips_Wide", {"hips": 1}), ("Chest_Big", {"chest": 1}),
    ("Belly", {"belly": 1}), ("Face_Round", {"round": 1}),
    ("Face_Long", {"long": 1}), ("Jaw_Wide", {"jaw": 1}),
    ("Chin_Long", {"chin_l": 1}), ("Cheekbones", {"cheekb": 1}),
    ("Nose_Long", {"nose_l": 1}), ("Nose_Wide", {"nose_w": 1}),
    ("Eyes_Big", {"eyes_big": 1}), ("Eyes_Apart", {"eyes_apart": 1}),
    ("Eyes_Tilt", {"eyes_tilt": 1}), ("Lips_Full", {"lips_full": 1}),
    ("Ears_Big", {"ears": 1}),
]


class P:
    """Sex numbers plus knob values (each sex has base knobs; keys add to them)."""

    def __init__(self, sex, **knobs):
        self.sex = sex
        self.__dict__.update(SEXES[sex])
        for k in KNOBS:
            setattr(self, k, float(self.base.get(k, 0.0)))
        for k, v in knobs.items():
            assert k in KNOBS, k
            setattr(self, k, getattr(self, k) + float(v))


def g(d, s):
    return math.exp(-(d / s) ** 2)


def g2(dx, sx, dz, sz):
    return math.exp(-(dx / sx) ** 2 - (dz / sz) ** 2)


def smooth(e0, e1, x):
    t = max(0.0, min(1.0, (x - e0) / (e1 - e0)))
    return t * t * (3 - 2 * t)


def spow(v, e):
    return math.copysign(abs(v) ** e, v)


def dang(a, b):
    """Difference of two angles in degrees, wrapped to [-180, 180]."""
    return (a - b + 180.0) % 360.0 - 180.0


def angular(feats, ang, pos, scale=1.0):
    """Radial factor from bumps (angle deg, width deg, position, spread, amount)."""
    k = 1.0
    for a0, wa, p0, sp, amp in feats:
        k += amp * scale * g(dang(ang, a0), wa) * g(pos - p0, sp)
    return k


# ------------------------------------------------------------------ builder

class Build:
    """Vertex positions (creation order), faces and per-vertex part tags. The
    face list depends only on code paths, never on parameters."""

    def __init__(self):
        self.co, self.tag, self.faces = [], [], []
        self.thumb, self.eyes = {}, {}

    def v(self, p, tag):
        self.co.append(Vector(p))
        self.tag.append(tag)
        return len(self.co) - 1

    def f(self, idx, mat):
        self.faces.append((list(idx), mat))

    def bridge(self, a, c, mat):
        """Join two closed loops (aligned start, same winding, any counts):
        quads where the loops step together, triangles elsewhere."""
        na, nc = len(a), len(c)
        i = j = 0
        while i < na or j < nc:
            ta, tc = (i + 1) / na, (j + 1) / nc
            m = mat(i % na) if callable(mat) else mat
            if i < na and j < nc and abs(ta - tc) < 1e-9:
                self.f((a[i], a[(i + 1) % na], c[(j + 1) % nc], c[j]), m)
                i, j = i + 1, j + 1
            elif j >= nc or (i < na and ta < tc):
                self.f((a[i], a[(i + 1) % na], c[j % nc]), m)
                i += 1
            else:
                self.f((a[i % na], c[(j + 1) % nc], c[j]), m)
                j += 1

    def tube(self, rings, mat):
        for a, c in zip(rings, rings[1:]):
            self.bridge(a, c, mat)

    def fan(self, ring, pole, mat):
        n = len(ring)
        for j in range(n):
            self.f((ring[j], ring[(j + 1) % n], pole), mat)


def mirror(q, s):
    return Vector((q.x * s, q.y, q.z))


# ------------------------------------------------------------------ torso
# z, half width, front depth, back depth, exponent, y centre, tilt, zone
TORSO = [
    (0.948, 0.152, 0.086, 0.096, 2.4, 0.012, 0.0, "hip"),
    (0.985, 0.150, 0.086, 0.094, 2.4, 0.011, 0.0, "hip"),
    (1.020, 0.143, 0.085, 0.086, 2.3, 0.009, 0.0, "hip"),
    (1.055, 0.134, 0.084, 0.078, 2.2, 0.006, 0.0, "waist"),
    (1.090, 0.127, 0.085, 0.070, 2.2, 0.004, 0.0, "waist"),
    (1.125, 0.126, 0.088, 0.071, 2.2, 0.003, 0.0, "waist"),
    (1.160, 0.132, 0.093, 0.080, 2.2, 0.003, 0.0, "rib"),
    (1.200, 0.142, 0.100, 0.088, 2.2, 0.003, 0.0, "rib"),
    (1.240, 0.152, 0.106, 0.094, 2.2, 0.003, 0.0, "rib"),
    (1.280, 0.160, 0.112, 0.098, 2.25, 0.003, 0.0, "chest"),
    (1.320, 0.164, 0.116, 0.100, 2.3, 0.003, 0.0, "chest"),
    (1.360, 0.166, 0.115, 0.102, 2.3, 0.004, 0.0, "chest"),
    (1.395, 0.180, 0.110, 0.102, 2.3, 0.005, 0.0, "sh"),
    (1.428, 0.181, 0.102, 0.098, 2.3, 0.006, 0.0, "sh"),
    (1.458, 0.178, 0.091, 0.093, 2.3, 0.008, 0.0, "sh"),
    (1.486, 0.166, 0.078, 0.085, 2.25, 0.009, 0.0, "sh"),
    (1.505, 0.126, 0.064, 0.076, 2.1, 0.010, 0.002, "trap"),
    (1.521, 0.090, 0.055, 0.066, 2.0, 0.010, 0.004, "trap"),
    (1.535, 0.054, 0.047, 0.055, 2.0, 0.009, 0.006, "neck"),
    (1.550, 0.048, 0.043, 0.050, 2.0, 0.007, 0.016, "neck"),
    (1.563, 0.045, 0.042, 0.048, 2.0, 0.005, 0.030, "neck"),
]
HOLE = 11          # arm hole spans torso rings HOLE..HOLE+4, columns 6..8
BAND = (8, 11)     # female bandeau between these rings
CROTCH = (0.0, 0.006, 0.872)
ARM_ROOT = (0.168, 1.442, 0.008, 0.059, 0.070)   # x, z, y, ry, rz


def glute(x, y, z, p):
    """Buttocks: forward displacement (+y = backward) for back-facing points."""
    ax = abs(x)
    u = ((ax - 0.072) / 0.078) ** 2 + ((z - 0.885) / 0.085) ** 2
    d = 0.026 * p.glute * (1 + 0.25 * p.weight + 0.4 * p.hips) * math.sqrt(max(0.0, 1 - u))
    d -= 0.010 * g(x, 0.012) * smooth(0.97, 0.90, z)   # cleft
    return d


def torso_ring(i, p):
    z, w, df, db, e, cy, tilt, zone = TORSO[i]
    kw = {"hip": p.hip_w, "waist": p.waist_w, "rib": p.rib_w,
          "chest": (p.rib_w + p.sh_w) / 2, "sh": p.sh_w, "trap": p.trap,
          "neck": p.neck_r}[zone]
    w *= kw
    if zone == "hip":
        db *= p.hip_d
        w += 0.030 * p.hips
    if zone == "waist":
        df *= p.waist_d
    fat = 1 + p.weight * (0.13 if zone != "neck" else 0.10)
    if zone in ("waist", "hip"):
        fat += p.weight * 0.06
    w, df, db = w * fat, df * fat, db * fat
    if zone in ("chest", "sh", "rib"):
        w *= 1 + 0.05 * p.muscle
        db *= 1 + 0.05 * p.muscle
    if zone == "sh":
        w += 0.030 * p.shoulders
    if zone == "trap":
        w *= 1 + 0.20 * p.muscle + 0.16 * p.shoulders
        z += 0.006 * p.muscle
    if zone == "neck":
        w *= 1 + 0.10 * p.muscle
        db *= 1 + 0.12 * p.muscle
    cloth = (p.under == "boxer" and i in (0, 1)) or (p.under == "briefs" and i == 0) \
        or (p.under == "briefs" and BAND[0] < i < BAND[1])
    if cloth:
        w, df, db = w + 0.003, df + 0.003, db + 0.003
    band = p.under == "briefs" and BAND[0] <= i <= BAND[1]
    pts = []
    for j in range(NT):
        a = 2 * math.pi * j / NT
        s, c = math.sin(a), math.cos(a)
        x = w * spow(s, 2 / e)
        y = cy - (df if c > 0 else db) * spow(c, 2 / e)
        zz = z - tilt * c / 2
        if i == 0:   # the leg saddle dips at the front and back centre
            zz -= 0.040 * max(c, 0) ** 4 + 0.028 * max(-c, 0) ** 4
        front, back, ax = max(c, 0.0), max(-c, 0.0), abs(x)
        sx = 1 if x >= 0 else -1
        if front > 0:
            # clavicles and the hollow under them, sternal notch
            t = (ax - 0.018) / 0.125
            if -0.2 < t < 1.2:
                zc = 1.492 + 0.006 * t + 0.003 * math.sin(math.pi * t)
                win = smooth(-0.2, 0.1, t) * smooth(1.2, 0.9, t)
                y -= (0.0035 - 0.001 * p.soft) * g(zz - zc, 0.007) * win * front
                y += 0.002 * g(zz - (zc - 0.022), 0.010) * win * front
            y += 0.006 * g2(x, 0.013, zz - 1.503, 0.010) * front
            # pectorals: crisp lower border rising toward the armpit
            pa = 0.013 * p.pecs * (1 + 0.8 * p.muscle) + 0.016 * p.chest * p.pecs
            if pa > 0:
                zb = 1.268 + 0.55 * max(ax - 0.07, 0)
                sh = smooth(zb - 0.008, zb + 0.014, zz) * (1 - smooth(1.34, 1.47, zz))
                sh *= g(ax - 0.075, 0.075) * smooth(0.004, 0.022, ax)
                y -= pa * sh * front
            # bust (the bandeau bridges the cleavage)
            ba = 0.040 * p.bust * (1 + 0.8 * p.chest + 0.25 * p.weight)
            if ba > 0:
                bx = max(ax, 0.088) if band else ax
                u = ((bx - 0.088) / 0.062) ** 2 + ((zz - 1.300) / (0.060 if zz < 1.30 else 0.070)) ** 2
                d = ba * math.sqrt(max(0.0, 1 - u)) ** 0.8 if u < 1 else 0.0
                y -= d * front ** 0.6
                zz -= 0.12 * d
                x += sx * 0.10 * d
            # belly, centre line, navel
            bel = 0.045 * p.belly + 0.022 * max(p.weight, 0)
            y -= bel * g2(x, 0.11, zz - 1.10, 0.085) * front
            y += (0.002 + 0.0015 * p.muscle) * g(x, 0.010) * smooth(1.03, 1.08, zz) * smooth(1.30, 1.26, zz) * front
            y += 0.004 * g2(x, 0.006, zz - 1.082, 0.006) * front
            # male bulge in the boxers
            y -= 0.011 * p.bulge * g2(x, 0.030, zz - 0.905, 0.030) * front
            # iliac flare at the sides
            x += sx * 0.004 * g(zz - 1.010, 0.025) * abs(s) * (1 - p.soft * 0.5)
        if back > 0:
            # spine groove, shoulder blades, lower-back muscles, glutes
            if 0.98 < zz < 1.52:
                y -= 0.005 * g(x, 0.013) * back
            y += (0.007 + 0.004 * p.muscle) * g2(ax - 0.082, 0.045, zz - 1.395, 0.055) * back
            y += 0.004 * g2(ax - 0.030, 0.016, zz - 1.090, 0.060) * back
            y += glute(x, y, zz, p) * back
        pts.append(Vector((x, y, zz)))
    return pts


def arm_root(p, s=1):
    x, z, y, ry, rz = ARM_ROOT
    x = (x + 0.022 * p.shoulders) * p.sh_w + p.arm_dx * 0.5
    k = p.arm_r * (1 + 0.12 * p.weight + 0.12 * p.muscle)
    out = []
    for i in range(NA):
        psi = math.radians(-30 + 30 * i)
        out.append(Vector((x * s, y + ry * k * math.sin(psi), z - rz * k * math.cos(psi))))
    return out


HOLE_COLS = [(6, 0), (7, 0), (8, 0), (8, 1), (8, 2), (8, 3), (8, 4), (7, 4), (6, 4),
             (6, 3), (6, 2), (6, 1)]
HOLE_INNER = [(7, 1), (7, 2), (7, 3)]


def build_torso(b, p):
    rings = [torso_ring(i, p) for i in range(len(TORSO))]
    for s in (1, -1):
        root = arm_root(p, s)
        for k, (j, r) in enumerate(HOLE_COLS):
            rings[HOLE + r][j if s > 0 else (NT - j) % NT] = root[k]
    skip = {(HOLE + r, j if s > 0 else (NT - j) % NT) for s in (1, -1) for j, r in HOLE_INNER}
    grid = [[None if (i, j) in skip else b.v(q, "torso%d" % i) for j, q in enumerate(ring)]
            for i, ring in enumerate(rings)]
    hole = {(HOLE + r, j if s > 0 else (NT - j - 1) % NT)
            for s in (1, -1) for r in range(4) for j in (6, 7)}
    for i in range(len(grid) - 1):
        for j in range(NT):
            if (i, j) in hole:
                continue
            mat = "piel"
            if p.under == "boxer" and i < 2:
                mat = "ropa_interior"
            if p.under == "briefs" and (i < 1 or BAND[0] <= i < BAND[1]):
                mat = "ropa_interior"
            jn = (j + 1) % NT
            b.f((grid[i][j], grid[i][jn], grid[i + 1][jn], grid[i + 1][j]), mat)
    loops = {s: [grid[HOLE + r][j if s > 0 else (NT - j) % NT] for j, r in HOLE_COLS]
             for s in (1, -1)}
    return grid, loops


# ------------------------------------------------------------------ arms
# x, centre z, centre y, half depth (y), half height (z)
ARM = [
    (0.194, 1.458, 0.010, 0.059, 0.064),
    (0.228, 1.456, 0.009, 0.057, 0.060),
    (0.262, 1.454, 0.008, 0.050, 0.052),
    (0.298, 1.453, 0.007, 0.044, 0.045),
    (0.340, 1.452, 0.006, 0.041, 0.041),
    (0.385, 1.452, 0.006, 0.038, 0.038),
    (0.427, 1.452, 0.008, 0.034, 0.035),
    (0.456, 1.452, 0.010, 0.033, 0.034),
    (0.484, 1.452, 0.008, 0.035, 0.036),
    (0.523, 1.452, 0.005, 0.038, 0.037),
    (0.575, 1.452, 0.003, 0.035, 0.032),
    (0.631, 1.451, 0.001, 0.030, 0.026),
    (0.680, 1.450, 0.000, 0.026, 0.020),
    (0.710, 1.450, 0.000, 0.027, 0.017),
    (0.728, 1.450, 0.000, 0.028, 0.016),
]
WRIST_X = 0.728
ARM_Z = 1.452
# angle (0 bottom, 90 back, 180 top, 270 front), width, x, spread, amount
ARM_F = [
    (180, 75, 0.215, 0.045, 0.12), (250, 45, 0.212, 0.035, 0.07), (110, 45, 0.212, 0.035, 0.07),
    (270, 40, 0.345, 0.045, 0.10), (90, 45, 0.330, 0.055, 0.08),
    (90, 22, 0.462, 0.012, 0.10), (270, 30, 0.459, 0.015, -0.06),
    (225, 35, 0.513, 0.035, 0.11), (320, 35, 0.528, 0.040, 0.06),
    (90, 25, 0.712, 0.010, 0.09),
]


def arm_rings(p):
    out = []
    kr = p.arm_r * (1 + 0.15 * p.weight)
    for n, (x, zc, yc, ry, rz) in enumerate(ARM):
        k = kr
        if n <= 3:
            k *= 1 + 0.16 * p.muscle + 0.07 * p.shoulders
            x += 0.016 * p.shoulders * (1 - n / 4)
            x = x * p.sh_w + p.arm_dx * (0.5 + n / 8)
        else:
            x += p.arm_dx
        xa = x - p.arm_dx
        pts = []
        for i in range(NA):
            psi = -30 + 30 * i
            sp, cp = math.sin(math.radians(psi)), math.cos(math.radians(psi))
            f = angular(ARM_F, psi % 360, xa, 1 + 0.8 * p.muscle)
            pts.append(Vector((x, yc + k * f * ry * sp, zc - k * f * rz * cp)))
        out.append(pts)
    return out


def hand_scale(v, p):
    wx = WRIST_X + p.arm_dx
    return Vector((wx + (v.x - wx) * p.hand, v.y * p.hand, ARM_Z + (v.z - ARM_Z) * p.hand))


# palm rings: x, half width, half thickness, y centre, z centre
PALM = [
    (0.752, 0.033, 0.0155, -0.002, 1.449),
    (0.782, 0.038, 0.0145, -0.002, 1.448),
    (0.812, 0.040, 0.0135, 0.000, 1.447),
]
FINGERS = [   # name, MCP x offset from the knuckle ring, lengths, radius, spread
    ("Index", -0.006, (0.040, 0.024, 0.019), 0.0088, -2.0),
    ("Middle", -0.005, (0.044, 0.027, 0.020), 0.0090, 0.0),
    ("Ring", -0.007, (0.041, 0.025, 0.019), 0.0086, 2.5),
    ("Little", -0.014, (0.032, 0.019, 0.017), 0.0076, 5.0),
]
THUMB_DIR = Vector((0.80, -0.54, -0.20)).normalized()
THUMB_LEN = (0.036, 0.028, 0.024)


def palm_rings(p):
    out = []
    for n, (x, hw, ht, yc, zc) in enumerate(PALM):
        x += p.arm_dx
        hw *= 1 + 0.04 * p.weight
        ht *= 1 + 0.06 * p.weight
        q = [(-1, -0.5), (-0.5, -1), (0, -1), (0.5, -1), (1, -0.5),
             (1, 0.5), (0.5, 1), (0, 1), (-0.5, 1), (-1, 0.5)]
        pts = [None] * NP
        for k, (qy, qz) in enumerate(q):
            z = zc + qz * ht
            if n < 2 and qz < 0:   # thenar and hypothenar pads
                z -= (0.0040 if qy < 0 else 0.0025) * (1.0 if qy != 0 else 0.4)
            if n == 2 and qz > 0:  # knuckles
                z += 0.0018
            pts[(k + 9) % NP] = hand_scale(Vector((x, yc + qy * hw, z)), p)
        out.append(pts)
    return out


def frame(d):
    up = Vector((0, 0, 1))
    u = (up - d * up.dot(d)).normalized()
    return u, d.cross(u)


def finger_tube(b, base, centers, sizes, d, tag, tip, knuckle=0.0):
    """Six-sided tube grown from a four-vert base loop: the base corners plus
    the middle of its two side edges, laid on an ellipse per ring; ends in a
    pole. knuckle lifts the first ring's top (dorsal) verts."""
    u, w = frame(d)
    pts = [b.co[i] for i in base]
    c0 = sum(pts, Vector()) / len(pts)
    lat = [((q - c0).dot(w), (q - c0).dot(u)) for q in pts]
    six = [lat[0], lat[1], ((lat[1][0] + lat[2][0]) / 2, (lat[1][1] + lat[2][1]) / 2),
           lat[2], lat[3], ((lat[3][0] + lat[0][0]) / 2, (lat[3][1] + lat[0][1]) / 2)]
    angs = [math.atan2(cu, cw) for cw, cu in six]
    rings = [base]
    for n, (c, (sw, su)) in enumerate(zip(centers, sizes)):
        ring = []
        for a in angs:
            q = c + w * math.cos(a) * sw + u * math.sin(a) * su
            if n == 0 and math.sin(a) > 0.3:
                q += u * knuckle
            ring.append(b.v(q, tag))
        rings.append(ring)
    b.tube(rings, "piel")
    b.fan(rings[-1], b.v(tip, tag), "piel")


def finger_joints(p):
    """Left-hand joint positions: {name: [joint0, joint1, joint2, tip]}."""
    kx = PALM[-1][0] + p.arm_dx
    zc = PALM[-1][4] - 0.001
    hw = PALM[-1][1]
    out = {}
    for f, (name, dx, lens, r, spread) in enumerate(FINGERS):
        yc = PALM[-1][3] + (-0.75 + 0.5 * f) * hw
        a = math.radians(spread)
        d = Vector((math.cos(a), math.sin(a), -0.02)).normalized()
        pts = [Vector((kx + dx, yc, zc))]
        for L in lens:
            pts.append(pts[-1] + d * L)
        out[name] = [hand_scale(q, p) for q in pts]
    return out


def build_arm(b, p, s, root_loop):
    tag = "L" if s > 0 else "R"
    rings = [root_loop]
    for pts in arm_rings(p):
        rings.append([b.v(mirror(q, s), "arm" + tag) for q in pts])
    palm = [[b.v(mirror(q, s), "hand" + tag) for q in pts] for pts in palm_rings(p)]
    b.tube(rings, "piel")
    b.bridge(rings[-1], palm[0], "piel")
    for n, (a, c) in enumerate(zip(palm, palm[1:])):
        for j in range(NP):
            if n == 0 and j == 8:   # the thumb grows from this face
                continue
            jn = (j + 1) % NP
            b.f((a[j], a[jn], c[jn], c[j]), "piel")
    knuck = palm[-1]
    bottom = [knuck[k] for k in (9, 0, 1, 2, 3)]
    top = [knuck[k] for k in (8, 7, 6, 5, 4)]
    joints = finger_joints(p)
    kmul = p.hand * (1 + 0.06 * p.weight)
    for f, (name, dx, lens, r, spread) in enumerate(FINGERS):
        base = [bottom[f], bottom[f + 1], top[f + 1], top[f]]
        J = [mirror(q, s) for q in joints[name]]
        d = (J[3] - J[0]).normalized()
        r *= kmul
        L = [(J[1] - J[0]).length, (J[2] - J[1]).length, (J[3] - J[2]).length]
        t0 = abs(b.co[base[0]].x - J[0].x) + 0.008
        st = [(t0, 1.0), (L[0] - 0.005, 0.92), (L[0] + 0.004, 0.90),
              (L[0] + L[1] - 0.004, 0.86), (L[0] + L[1] + 0.003, 0.84),
              (L[0] + L[1] + L[2] * 0.70, 0.80)]
        centers = [J[0] + d * t for t, _ in st]
        sizes = [(r * k, r * k * 0.88) for _, k in st]
        tip = J[0] + d * (L[0] + L[1] + L[2] - 0.002) - Vector((0, 0, 0.0012))
        finger_tube(b, base, centers, sizes, d, "fing" + tag, tip, knuckle=0.0016 * p.hand)
    # thumb from the palm side face between palm rings 0 and 1
    tb = [palm[0][8], palm[0][9], palm[1][9], palm[1][8]]
    bc = sum((b.co[i] for i in tb), Vector()) / 4
    d = mirror(THUMB_DIR, s).normalized()
    TJ = [bc - d * 0.004]
    for L in THUMB_LEN:
        TJ.append(TJ[-1] + d * L * p.hand)
    tl = [(TJ[k + 1] - TJ[k]).length for k in range(3)]
    st = [(0.015, 0.0160, 0.0130), (tl[0] - 0.004, 0.0112, 0.0098),
          (tl[0] + 0.004, 0.0106, 0.0094), (tl[0] + tl[1] - 0.004, 0.0098, 0.0086),
          (tl[0] + tl[1] + 0.003, 0.0094, 0.0082), (sum(tl) - 0.008, 0.0084, 0.0074)]
    centers = [TJ[0] + d * t for t, _, _ in st]
    sizes = [(sw * kmul, su * kmul) for _, sw, su in st]
    finger_tube(b, tb, centers, sizes, d, "fing" + tag, TJ[3])
    b.thumb[s] = TJ


# ------------------------------------------------------------------ legs
# z, centre x, centre y, outer, inner, front, back radii
LEG = [
    (0.858, 0.090, 0.012, 0.086, 0.074, 0.080, 0.078),
    (0.815, 0.092, 0.008, 0.082, 0.070, 0.078, 0.070),
    (0.760, 0.094, 0.002, 0.076, 0.064, 0.073, 0.065),
    (0.700, 0.096, -0.002, 0.068, 0.058, 0.066, 0.060),
    (0.640, 0.097, -0.004, 0.059, 0.052, 0.058, 0.054),
    (0.590, 0.098, -0.006, 0.051, 0.048, 0.053, 0.048),
    (0.552, 0.099, -0.007, 0.046, 0.046, 0.049, 0.044),
    (0.524, 0.099, -0.008, 0.044, 0.043, 0.048, 0.042),
    (0.500, 0.100, -0.006, 0.044, 0.043, 0.045, 0.042),
    (0.474, 0.100, -0.003, 0.043, 0.042, 0.041, 0.045),
    (0.435, 0.101, 0.002, 0.046, 0.044, 0.039, 0.054),
    (0.390, 0.101, 0.005, 0.047, 0.045, 0.037, 0.057),
    (0.335, 0.102, 0.006, 0.042, 0.039, 0.035, 0.048),
    (0.275, 0.102, 0.006, 0.035, 0.032, 0.031, 0.037),
    (0.210, 0.103, 0.007, 0.029, 0.027, 0.028, 0.028),
    (0.150, 0.103, 0.008, 0.025, 0.024, 0.025, 0.022),
    (0.108, 0.104, 0.010, 0.026, 0.026, 0.025, 0.021),
]
# angle (0 front, 90 outer, 180 back, -90 inner), width, z, spread, amount
LEG_F = [
    (-90, 40, 0.800, 0.070, 0.06), (55, 40, 0.680, 0.100, 0.07), (0, 35, 0.700, 0.100, 0.04),
    (-45, 30, 0.575, 0.035, 0.10), (0, 28, 0.522, 0.018, 0.10),
    (40, 15, 0.505, 0.020, -0.05), (-40, 15, 0.505, 0.020, -0.05), (180, 40, 0.500, 0.020, -0.04),
    (-145, 35, 0.385, 0.050, 0.12), (145, 35, 0.410, 0.045, 0.08),
    (-20, 30, 0.300, 0.100, -0.03), (180, 40, 0.180, 0.050, -0.08),
    (-90, 28, 0.112, 0.012, 0.16), (90, 28, 0.100, 0.012, 0.14),
]
# foot rings: centre, tilt (deg), outer, inner, front (shin, then instep), back (heel, then sole)
FOOT = [
    ((0.104, 0.006, 0.064), 45, 0.031, 0.030, 0.033, 0.062),
    ((0.104, -0.034, 0.048), 72, 0.036, 0.035, 0.037, 0.050),
    ((0.106, -0.078, 0.039), 86, 0.039, 0.036, 0.031, 0.040),
    ((0.109, -0.122, 0.027), 90, 0.042, 0.039, 0.022, 0.027),
    ((0.111, -0.158, 0.021), 90, 0.040, 0.038, 0.016, 0.021),
    ((0.112, -0.184, 0.017), 90, 0.032, 0.031, 0.013, 0.016),
]
TOE_TIP = (0.108, -0.200, 0.015)
TOP = 1.806 - 0.010 - 0.08 * 0.138   # crown height after head_T; builds are scaled to it
ANKLE = Vector((0.104, 0.012, 0.082))


def leg_rings(p):
    out = []
    for n, (z, xc, yc, ro, ri, rf, rb) in enumerate(LEG):
        xc *= p.leg_x
        k = p.thigh_r if n <= 5 else (p.calf_r if n >= 9 else (p.thigh_r + p.calf_r) / 2)
        k *= 1 + p.weight * (0.17 if n <= 4 else 0.09)
        if n <= 2:
            ro += 0.018 * p.hips * (1 - n / 3)
        cloth = (p.under == "boxer" and n in (0, 1))
        if cloth:
            ro, ri, rf, rb = ro + 0.003, ri + 0.003, rf + 0.003, rb + 0.003
        lift = 0.014 if (n == 0 and p.under == "briefs") else 0.0
        pts = []
        for i in range(NL):
            phi = -67.5 + 22.5 * i
            sp, cp = math.sin(math.radians(phi)), math.cos(math.radians(phi))
            f = angular(LEG_F, phi, z, 1 + 0.6 * p.muscle)
            if p.soft and n >= 9:   # softer female calves
                f = 1 + (f - 1) * 0.6
            ri_ = ri * (p.thigh_in if n <= 5 else 1.0)   # thigh gap
            x = xc + k * f * sp * (ro if sp > 0 else ri_)
            y = yc - k * f * cp * (rf if cp > 0 else rb)
            if cp < 0:
                y += glute(x, y, z, p) * (-cp)
            pts.append(Vector((x, y, z + lift * max(sp, 0))))
        out.append(pts)
    return out


def foot_rings(p):
    out = []
    ax = ANKLE.x * p.leg_x
    for n, ((cx, cy, cz), beta, ro, ri, rf, rb) in enumerate(FOOT):
        bt = math.radians(beta)
        v = Vector((0, -math.cos(bt), math.sin(bt)))
        c = Vector((ax + (cx - ANKLE.x) * p.foot, ANKLE.y + (cy - ANKLE.y) * p.foot,
                    cz * (0.5 + 0.5 * p.foot)))
        arch = (0.0, 0.6, 1.0, 0.25, 0.0, 0.0)[n] * 0.011 * p.foot
        toe = (0.0, 0.0, 0.0, 0.0, 0.5, 1.0)[n] * 0.008 * p.foot
        pts = []
        for i in range(NL):
            phi = -67.5 + 22.5 * i
            sp, cp = math.sin(math.radians(phi)), math.cos(math.radians(phi))
            q = c + Vector((sp * (ro if sp > 0 else ri) * p.foot * p.foot_w, 0, 0)) \
                + v * cp * (rf if cp > 0 else rb) * p.foot
            q.z = max(q.z, 0.0)
            if cp < 0 and sp < 0:   # inner sole lifts into the arch
                q.z += arch * (-sp) ** 1.5 * (-cp)
            if sp < 0:               # big toe reaches further
                q.y -= toe * (-sp)
            pts.append(q)
        out.append(pts)
    tip = Vector((ax + (TOE_TIP[0] - ANKLE.x) * p.foot, ANKLE.y + (TOE_TIP[1] - ANKLE.y) * p.foot,
                  TOE_TIP[2]))
    return out, tip


def build_leg(b, p, s, torso0, crotch):
    tag = "L" if s > 0 else "R"
    half = [torso0[j if s > 0 else (NT - j) % NT] for j in range(NT // 2 + 1)]
    rings = [half + [crotch]]
    for pts in leg_rings(p):
        rings.append([b.v(mirror(q, s), "leg" + tag) for q in pts])
    fr, tip = foot_rings(p)
    for pts in fr:
        rings.append([b.v(mirror(q, s), "foot" + tag) for q in pts])
    under = {"boxer": 3, "briefs": 1}[p.under]
    for i in range(len(rings) - 1):
        b.bridge(rings[i + 1], rings[i], "ropa_interior" if i < under else "piel")
    pole = b.v(mirror(tip, s), "foot" + tag)
    last = rings[-1]
    for j in range(NL):
        b.f((pole, last[(j + 1) % NL], last[j]), "piel")


# ------------------------------------------------------------------ head
# front z, back z, half width, front y, back y, front exponent, back exponent, density
HEAD = [
    (1.552, 1.592, 0.044, -0.044, 0.050, 2.0, 2.0, 0.25),
    (1.556, 1.612, 0.045, -0.056, 0.062, 1.9, 2.0, 0.40),
    (1.561, 1.632, 0.048, -0.068, 0.075, 1.50, 2.0, 0.55),
    (1.568, 1.650, 0.052, -0.077, 0.087, 1.15, 2.0, 0.62),
    (1.579, 1.665, 0.054, -0.082, 0.096, 1.20, 2.0, 0.65),
    (1.591, 1.678, 0.056, -0.083, 0.102, 1.30, 2.0, 0.65),
    (1.602, 1.688, 0.058, -0.084, 0.106, 1.45, 2.0, 0.65),
    (1.611, 1.697, 0.060, -0.085, 0.109, 1.60, 2.0, 0.65),
    (1.620, 1.705, 0.062, -0.086, 0.111, 1.75, 2.0, 0.65),
    (1.630, 1.713, 0.065, -0.087, 0.112, 1.90, 2.0, 0.65),
    (1.640, 1.721, 0.068, -0.087, 0.113, 2.15, 2.0, 0.65),
    (1.650, 1.728, 0.071, -0.086, 0.113, 2.3, 2.0, 0.65),
    (1.660, 1.735, 0.074, -0.085, 0.112, 2.4, 2.0, 0.65),
    (1.671, 1.742, 0.077, -0.084, 0.111, 2.45, 2.0, 0.65),
    (1.683, 1.750, 0.079, -0.085, 0.108, 2.45, 2.0, 0.65),
    (1.697, 1.758, 0.080, -0.087, 0.104, 2.4, 2.0, 0.65),
    (1.714, 1.768, 0.081, -0.088, 0.098, 2.35, 2.0, 0.62),
    (1.734, 1.778, 0.080, -0.086, 0.090, 2.3, 2.0, 0.58),
    (1.754, 1.788, 0.069, -0.076, 0.075, 2.2, 2.0, 0.52),
    (1.772, 1.796, 0.057, -0.060, 0.058, 2.1, 2.0, 0.45),
    (1.788, 1.801, 0.043, -0.043, 0.040, 2.05, 2.0, 0.38),
    (1.799, 1.804, 0.026, -0.024, 0.022, 2.0, 2.0, 0.30),
]
CROWN = (0.0, 0.004, 1.806)


def head_T(q):
    """Head proportions applied to everything above the neck (head, eyes,
    brows, ears, upper neck): a shorter, rounder cranium wider toward the
    back, a slightly shorter face, the head 1 cm lower (shorter neck) and
    leaning a little forward. Identity below z = 1.535 so the neck joins."""
    x, y, z = q
    if z <= 1.535:
        return Vector(q)
    ze = 1.668
    d = z - ze
    if d > 0:
        z2 = z - 0.08 * d * smooth(0.0, 0.03, d)
    else:
        z2 = z + 0.04 * (-d) * smooth(0.0, 0.02, -d) * smooth(1.548, 1.566, z)
    y2 = y * (1 + 0.07 * smooth(0.02, 0.09, y) * smooth(1.62, 1.70, z)) if y > 0 else y
    x2 = x * (1 + 0.03 * smooth(1.66, 1.72, z))
    w = smooth(1.535, 1.575, z)
    return Vector((x2, y2 - 0.008 * w, z2 - 0.010 * w))
HEAD_C = Vector((0.0, 0.010, 1.690))
R_LB, R_M, R_UB = 6, 7, 8   # rings that draw the lower lip, mouth line, upper lip
MOUTH = (1.6105, 0.0145)    # z of the mouth line, half width
EYE = (0.0330, 1.668)       # x, z of the eye centre


def head_rings_params(p):
    out = []
    rnd = p.round + 0.5 * p.soft
    for n, (zf, zb, W, yf, yb, ef, eb, dens) in enumerate(HEAD):
        if n <= 12:   # long face: the lower face stretches down
            t = (12 - n) / 12
            zf -= 0.014 * p.long * t
            zb -= 0.005 * p.long * t
        if n <= 5:
            zf -= 0.008 * p.chin_l * (1 - n / 6)
            yf -= 0.004 * p.chin_l * (1 if 3 <= n <= 5 else 0.4)
        # every per-ring change fades in and out over several rings: a step
        # between neighbouring rings shows as a dark crease across the face
        jw = smooth(1, 4, n) * (1 - smooth(8, 12, n))
        W *= 1 + (p.jaw_w - 1) * (1 - smooth(9, 13, n)) + 0.10 * p.jaw * jw
        ef += (0.35 * p.jaw + 0.15 * (1 - p.soft)) * jw
        if 1 <= n <= 13:
            W += 0.006 * rnd * math.sin(math.pi * (n - 1) / 12)
        ef += 0.45 * rnd * smooth(1, 3, n) * (1 - 0.7 * smooth(5, 10, n)) * (1 - smooth(11, 14, n))
        if n in (3, 4):
            ef *= 0.88 + 0.12 * p.chin
        if n <= 8:
            W *= 1 + 0.07 * p.weight * (1 - n / 9)
            yf -= 0.006 * max(p.weight, 0) * (1 if n <= 2 else 0)
        if n <= 1:
            W *= p.neck_r ** 0.5 * (1 + 0.06 * p.muscle)
        out.append((zf, zb, W, yf, yb, ef, eb, dens))
    return out


def head_point(ring, alpha):
    zf, zb, W, yf, yb, ef, eb, _ = ring
    s, c = math.sin(alpha), math.cos(alpha)
    wgt = (1 + c) / 2
    e = ef * wgt + eb * (1 - wgt)
    x = W * spow(s, 2 / e)
    y = yf * abs(c) ** (2 / e) if c > 0 else yb * abs(c) ** (2 / e)
    return Vector((x, y, zb + (zf - zb) * wgt)), max(c, 0.0)


def mouth_z(n, x, z, front, p):
    """The three mouth rings follow the lip outline near the mouth and their
    own height elsewhere; they meet at the mouth corners."""
    zm, hw = MOUTH
    hw *= 1 + 0.10 * p.lips_full
    blend = front ** 2 * smooth(2.6 * hw, 1.6 * hw, abs(x))
    if n == R_M:
        return z + (zm - z) * blend
    t = max(0.0, 1 - (x / hw) ** 2)
    lf = p.lips * (1 + 0.6 * p.lips_full)
    out = smooth(hw, 2.0 * hw, abs(x))
    if n == R_UB:
        lip = 0.0030 * lf * t ** 0.6 * (1 - 0.15 * g(x, 0.0025))   # small cupid's bow
        target = zm + max(lip, (z - zm) * out, 0.0006)
    else:
        lip = 0.0036 * lf * t ** 0.6
        target = zm - max(lip, (zm - z) * out, 0.0006)
    return z + (target - z) * blend


def head_fields(q, front, p):
    """Anime face: soft planes, minimal nose, small mouth, shallow sockets."""
    x, y, z = q
    if front <= 0.05:
        return q
    m = min(1.0, (front - 0.05) / 0.4)
    ax, sx = abs(x), (1 if x >= 0 else -1)
    # nose: a small tip and a faint bridge
    tipz = 1.641 - 0.004 * p.nose_l
    amp = 0.0062 * p.nose * (1 + 0.50 * p.nose_l)
    wx = 0.0048 * (1 + 0.6 * p.nose_w)
    prof = g(z - tipz, 0.0065) if z > tipz else g(z - tipz, 0.0035)
    y -= amp * g(x, wx) * prof * m
    # light lips and the mouth line
    zm, hw = MOUTH
    hw *= 1 + 0.10 * p.lips_full
    lf = p.lips * (1 + 0.9 * p.lips_full)
    xm = math.exp(-(x / hw) ** 4)
    y -= 0.0016 * lf * g(z - (zm - 0.0026), 0.0030) * xm * m
    y -= 0.0010 * lf * g(z - (zm + 0.0022), 0.0025) * xm * m
    y += 0.0012 * g(z - zm, 0.0015) * math.exp(-(x / (hw * 1.15)) ** 4) * m
    # small pointed chin
    y -= 0.0030 * p.chin * g2(x, 0.009, z - 1.577, 0.008) * m
    # soft cheeks (more on the female and round faces)
    ck = 0.0018 * (p.soft + p.round)
    y -= ck * g2(ax - 0.038, 0.020, z - 1.632, 0.018) * m
    # high cheekbones
    cb = 0.0025 * p.cheek * (1 + 1.4 * p.cheekb)
    gcb = g2(ax - 0.054, 0.016, z - 1.656, 0.011) * m
    x += sx * cb * gcb
    y -= 0.6 * cb * gcb
    # shallow eye sockets and a light brow ridge
    ex = EYE[0] + 0.0045 * p.eyes_apart
    y += eye_socket((ax - ex) * math.cos(math.radians(10)), z - EYE[1], p) * m
    y -= 0.0018 * p.brow * g2(ax - 0.030, 0.030, z - 1.697, 0.006) * m
    return Vector((x, y, z))


def build_head(b, p, neck_ring):
    rp = head_rings_params(p)
    grid = []
    for n, ring in enumerate(rp):
        row = []
        for k in range(NH):
            u = k / NH
            alpha = 2 * math.pi * u - ring[7] * math.sin(2 * math.pi * u)
            q, front = head_point(ring, alpha)
            if n in (R_LB, R_M, R_UB):
                q.z = mouth_z(n, q.x, q.z, front, p)
            q = head_fields(q, front, p)
            row.append(b.v(q, "head%d" % n))
        grid.append(row)
    b.bridge(neck_ring, grid[0], "piel")
    hw = MOUTH[1] * (1 + 0.10 * p.lips_full)

    def mat(ra):
        def f(k):
            if ra in (grid[R_LB], grid[R_M]):
                xs = (abs(b.co[ra[k]].x) + abs(b.co[ra[(k + 1) % NH]].x)) / 2
                if b.co[ra[k]].y < -0.05 and xs < hw * 0.92:
                    return "labios"
            return "piel"
        return f
    for ra, rc in zip(grid, grid[1:]):
        b.bridge(ra, rc, mat(ra))
    crown = b.v(Vector(CROWN), "head_top")
    for k in range(NH):
        b.f((grid[-1][k], grid[-1][(k + 1) % NH], crown), "piel")
    return grid


def head_bvh(b, grid):
    idx = sorted({i for row in grid for i in row})
    remap = {i: n for n, i in enumerate(idx)}
    polys = [(remap[r0[k]], remap[r0[(k + 1) % NH]], remap[r1[(k + 1) % NH]], remap[r1[k]])
             for r0, r1 in zip(grid, grid[1:]) for k in range(NH)]
    return BVHTree.FromPolygons([b.co[i] for i in idx], polys)


def surface(bvh, origin, direction):
    hit = bvh.ray_cast(Vector(origin), Vector(direction).normalized())
    assert hit[0] is not None, origin
    return hit[0], hit[1]


def point_in(poly, x, z):
    inside = False
    n = len(poly)
    for i in range(n):
        x0, z0 = poly[i]
        x1, z1 = poly[(i + 1) % n]
        if (z0 > z) != (z1 > z) and x < x0 + (z - z0) * (x1 - x0) / (z1 - z0):
            inside = not inside
    return inside


def eye_frame(p):
    ex = EYE[0] + 0.0045 * p.eyes_apart
    fwd = Vector((math.sin(math.radians(10)), -math.cos(math.radians(10)), 0))
    right = Vector((math.cos(math.radians(10)), math.sin(math.radians(10)), 0))
    return ex, EYE[1], fwd, right, Vector((0, 0, 1))


def eye_dims(p):
    k = p.eye * (1 + 0.25 * p.eyes_big)
    return 0.0165 * k, 0.0122 * k * p.eye_h, 0.0080 * k * p.eye_h, 0.10 + 0.22 * p.eyes_tilt, k


def eye_socket(lx, lz, p):
    """Depth of the skin under the eye piece (eye-local coords): the flat anime
    eye sits clear of the skin inside, and on it at the outline."""
    hw, hu, hd, tilt, _ = eye_dims(p)
    zz = lz - tilt * lx
    u = (lx / hw) ** 2 + (zz / (hu if zz > 0 else hd)) ** 2
    return 0.003 * (1 - smooth(0.5, 1.0, u))


def eye_outline(p):
    """Anime eye outline in eye-local (x outward, z up): a high, flat upper lid
    with a sharp outer corner, a gentle lower lid."""
    hw, hu, hd, tilt, k = eye_dims(p)
    pts = []
    for i in range(16):
        t = 2 * math.pi * i / 16
        c, sn = math.cos(t), math.sin(t)
        lx = hw * c
        if sn > 0:
            lz = hu * spow(sn, 0.55) * (1 - 0.25 * max(c, 0) ** 2)   # flat top, lower toward the outer corner
        else:
            lz = hd * spow(sn, 0.9)
        lz += tilt * lx
        pts.append((lx, lz))
    return pts, k


def build_eye(b, p, s, bvh):
    """Anime eye on the skin: sclera, big iris with a dark rim and darker top,
    pupil. The iris rings follow the eye bone, the white stays with the head."""
    ex, ez, fwd, right, up = eye_frame(p)
    outline, k = eye_outline(p)

    def on_skin(lx, lz, off):
        guess = Vector((ex, -0.06, ez)) + right * lx + up * lz
        pt, _ = surface(bvh, guess + fwd * 0.2, -fwd)
        return pt + fwd * (off + eye_socket(lx, lz, p))

    centre, _ = surface(bvh, Vector((ex, -0.3, ez)), (0, 1, 0))
    rx, rz = 0.0082 * k, 0.0112 * k * p.eye_h
    icx, icz = -0.0004 * k, -0.0006 * k
    ts = [2 * math.pi * i / 16 for i in range(16)]

    def iris_pt(t, frac):
        lx, lz = icx + rx * math.cos(t) * frac, icz + rz * math.sin(t) * frac
        kk = 1.0
        while not point_in(outline, lx / 0.93, lz / 0.93) and kk > 0.2:   # tuck under the lids
            kk -= 0.04
            lx, lz = icx + rx * math.cos(t) * frac * kk, icz + rz * math.sin(t) * frac * kk
        return lx, lz
    fracs = (0.40, 0.72, 0.86, 1.0)
    offs = (0.0011, 0.0010, 0.0009, 0.0008)
    iris = [[on_skin(*iris_pt(t, f), o) for t in ts] for f, o in zip(fracs, offs)]
    out = [on_skin(lx, lz, 0.0006) for lx, lz in outline]
    inner = [on_skin(lx * 1.15, lz * 1.15, -0.004) for lx, lz in outline]
    sd = "L" if s > 0 else "R"
    rings = [[b.v(mirror(q, s), "iris" + sd) for q in r] for r in iris]
    pole = b.v(mirror(centre + fwd * (0.0012 + eye_socket(0, 0, p)), s), "iris" + sd)
    white = [[b.v(mirror(q, s), "eye" + sd) for q in r] for r in (out, inner)]
    back = b.v(mirror(centre - fwd * 0.008, s), "eye" + sd)

    def dark_top(m):
        def f(i):
            sn = math.sin(ts[i] + math.pi / 16)
            return "ojos_pupila" if sn > 0.55 else m
        return f
    b.fan(rings[0], pole, "ojos_pupila")
    b.bridge(rings[0], rings[1], dark_top("ojos_iris"))
    b.bridge(rings[1], rings[2], dark_top("ojos_iris"))
    b.bridge(rings[2], rings[3], "ojos_pupila")
    b.bridge(rings[3], white[0], "ojos_blanco")
    b.bridge(white[0], white[1], "ojos_blanco")
    b.fan(white[1], back, "ojos_blanco")
    return mirror(centre, s), [mirror(on_skin(lx, lz, 0.0), s) for lx, lz in outline]


def strip(b, pts, tag, mat):
    """Closed four-sided strip along (point, normal, half height, lift) samples."""
    rings = []
    for i, (q, nrm, h, lift) in enumerate(pts):
        t = (pts[min(i + 1, len(pts) - 1)][0] - pts[max(i - 1, 0)][0]).normalized()
        upv = nrm.cross(t).normalized()
        if upv.z < 0:
            upv = -upv
        lo, hi = -0.0010, lift
        rings.append([b.v(v, tag) for v in (q - upv * h + nrm * lo, q - upv * h + nrm * hi,
                                            q + upv * h + nrm * hi, q + upv * h + nrm * lo)])
    for a, c in zip(rings, rings[1:]):
        for j in range(4):
            b.f((a[j], a[(j + 1) % 4], c[(j + 1) % 4], c[j]), mat)
    b.f(rings[0][::-1], mat)
    b.f(rings[-1], mat)


def build_lash(b, p, s, bvh):
    """Thick upper lash line along the upper lid (hair colour), with a small
    flick at the outer corner on the female."""
    ex, ez, fwd, right, up = eye_frame(p)
    outline, k = eye_outline(p)
    upper = [outline[i] for i in (8, 7, 6, 5, 4, 3, 2, 1, 0)]   # inner corner -> outer corner
    flick = (0.0006 + 0.0035 * (p.lash - 1.0) / 0.7) * k   # always there: same topology
    lx, lz = outline[0]
    upper.append((lx + flick, lz + flick * 0.6))
    pts = []
    n = len(upper)
    for i, (lx, lz) in enumerate(upper):
        t = i / (n - 1)
        h = (0.0007 + 0.0010 * t) * p.lash * k
        guess = Vector((ex, -0.06, ez)) + right * lx + up * (lz + h * 0.6)
        hit, nrm = surface(bvh, guess + fwd * 0.2, -fwd)
        pts.append((mirror(hit, s), Vector((nrm.x * s, nrm.y, nrm.z)), h, 0.0024))
    strip(b, pts, "lash" + ("L" if s > 0 else "R"), "cejas")


def build_brow(b, p, s, bvh):
    """Thin, high anime brow; a little straighter and thicker on the male."""
    ex, ez, fwd, right, up = eye_frame(p)
    pts = []
    for i in range(7):
        t = i / 6
        x = 0.012 + 0.0035 * p.eyes_apart + 0.044 * t
        arch = (0.0065 if p.soft else 0.0040) * math.sin(math.pi * (t * 0.9 + 0.05))
        z = 1.6955 + arch - 0.003 * t + 0.004 * p.eyes_tilt * (t - 0.5)
        hit, nrm = surface(bvh, (x, -0.3, z), (0, 1, 0))
        h = (0.0016 - 0.0009 * t) * p.brow_h * (1.2 if not p.soft else 1.0)
        pts.append((mirror(hit, s), Vector((nrm.x * s, nrm.y, nrm.z)), h, 0.0016))
    strip(b, pts, "brow" + ("L" if s > 0 else "R"), "cejas")


def build_ear(b, p, s, bvh):
    """Simple anime ear: rim, a shallow bowl, attached along the front."""
    tag = "ear" + ("L" if s > 0 else "R")
    k = 1 + 0.30 * p.ears
    hit, nrm = surface(bvh, (0.3, 0.012, 1.664), (-1, 0, 0))
    out = Vector((1, 0, 0))
    upv = Vector((0, 0.15, 1)).normalized()
    backv = upv.cross(out).normalized()
    if backv.y < 0:
        backv = -backv
    origin = hit + backv * 0.004 * k

    def ring(scale, o, flare):
        pts = []
        for i in range(10):
            t = 2 * math.pi * i / 10
            c, sn = math.cos(t), math.sin(t)
            lb = 0.0140 * c * (1.0 if sn > 0 else 0.75) * scale
            lu = 0.0230 * sn * scale - (0.003 if sn < 0 else 0) * scale
            pts.append(origin + (backv * lb + upv * lu) * k + out * (o + flare * max(c, 0)) * k)
        return pts
    rs = [ring(0.50, -0.010, 0.0), ring(1.0, 0.002, 0.004), ring(0.82, 0.005, 0.004),
          ring(0.50, 0.0015, 0.0015)]
    rings = [[b.v(mirror(q, s), tag) for q in r] for r in rs]
    b.fan(rings[0], b.v(mirror(origin - out * 0.010 * k, s), tag), "piel")
    b.tube(rings, "piel")
    b.fan(rings[-1], b.v(mirror(origin, s), tag), "piel")


# ------------------------------------------------------------------ whole body

def build(p):
    b = Build()
    grid, loops = build_torso(b, p)
    crotch = b.v(Vector(CROTCH) + Vector((0, 0, 0.004 * p.weight)), "crotch")
    for s in (1, -1):
        build_leg(b, p, s, grid[0], crotch)
    for s in (1, -1):
        build_arm(b, p, s, loops[s])
    hg = build_head(b, p, grid[-1])
    bvh = head_bvh(b, hg)
    for s in (1, -1):   # eye pieces use only the left raycasts, mirrored
        c, _ = build_eye(b, p, 1 if s > 0 else -1, bvh)
        b.eyes[s] = c
        build_lash(b, p, s, bvh)
        build_brow(b, p, s, bvh)
        build_ear(b, p, s, bvh)
    b.co = [head_T(q) for q in b.co]
    b.eyes = {s: head_T(e) for s, e in b.eyes.items()}
    b.thumb = {s: [head_T(q) for q in tj] for s, tj in b.thumb.items()}
    k = p.height / TOP
    b.co = [q * k for q in b.co]
    b.eyes = {s: e * k for s, e in b.eyes.items()}
    b.thumb = {s: [q * k for q in tj] for s, tj in b.thumb.items()}
    return b


# ------------------------------------------------------------------ skeleton

def joints(p):
    """Bone heads/tails in metres for this sex (knobs never move bones)."""
    k = p.height / TOP
    J = {
        "Hips": ((0, 0.010, 0.955), (0, 0.008, 1.050)),
        "Spine": ((0, 0.008, 1.050), (0, 0.006, 1.170)),
        "Chest": ((0, 0.006, 1.170), (0, 0.007, 1.300)),
        "UpperChest": ((0, 0.007, 1.300), (0, 0.012, 1.500)),
    }
    nk = head_T(Vector((0, 0.020, 1.598)))
    J["Neck"] = ((0, 0.010, 1.500), tuple(nk))
    J["Head"] = (tuple(nk), (0, nk.y, TOP))
    for s, side in ((1, "Left"), (-1, "Right")):
        def sx(v):
            return (v[0] * s, v[1], v[2])
        shx = 0.176 * p.sh_w + p.arm_dx * 0.5
        elb = 0.459 + p.arm_dx
        wr = WRIST_X + p.arm_dx
        J[side + "Shoulder"] = (sx((0.020, 0.006, 1.480)), sx((shx, 0.008, 1.455)))
        J[side + "UpperArm"] = (sx((shx, 0.008, 1.455)), sx((elb, 0.010, ARM_Z)))
        J[side + "LowerArm"] = (sx((elb, 0.010, ARM_Z)), sx((wr, 0.0, ARM_Z - 0.002)))
        fj = finger_joints(p)
        J[side + "Hand"] = (sx((wr, 0.0, ARM_Z - 0.002)), sx(tuple(fj["Middle"][0])))
        for name, pts in fj.items():
            for seg, q0, q1 in zip(("Proximal", "Intermediate", "Distal"), pts, pts[1:]):
                J[side + name + seg] = (sx(tuple(q0)), sx(tuple(q1)))
        hx = 0.088 * p.leg_x
        knee = (0.100 * p.leg_x, -0.004, 0.500)
        ax = ANKLE.x * p.leg_x
        J[side + "UpperLeg"] = (sx((hx, 0.006, 0.950)), sx(knee))
        J[side + "LowerLeg"] = (sx(knee), sx((ax, ANKLE.y, ANKLE.z)))
        ball = (ax + 0.005 * p.foot, ANKLE.y + (-0.122 - ANKLE.y) * p.foot, 0.024)
        J[side + "Foot"] = (sx((ax, ANKLE.y, ANKLE.z)), sx(ball))
        J[side + "Toes"] = (sx(ball), sx((ax + 0.004 * p.foot, ANKLE.y + (-0.192 - ANKLE.y) * p.foot, 0.024)))
    return {n: (Vector(h) * k, Vector(t) * k) for n, (h, t) in J.items()}
