"""Sitting on the floor (not a bench): sit down, seated idle loop, stand up; male (gothic set, flat boots) and
female (long-skirt kit, heels). Three clips per sex for Unity Humanoid: AN_humano_<m|f>_SitDown, _SitIdle (loop)
and _StandUp; SitDown ends exactly on the idle's first frame and StandUp starts on it.

Method (kit-animaciones book): key poses, not joint curves. Each key is a pose descriptor in world terms (pelvis,
spine angles, where each palm and each foot is and how it is turned, knee and elbow poles); keys are interpolated
per channel with a monotone cubic (no overshoot: a held contact stays exactly still, a clip starts and ends at
rest), the head, neck and fingers follow a few frames late (overlap), and each frame is solved with two-bone IK
for legs and arms (pole by the hinge, forearm takes part of the hand's twist), then baked to plain FK keys.
Kneeling knees are pinned: the pelvis slides in the floor plane so each pinned hip stays a thigh away from its
knee. Contact heights (seat, feet, floor hand, knees, forearm on the knee, hand on the lap) are measured on the
posed meshes and set before the clips are built.

Imports the walk (animacion_caminata_ik as w) and the run (animacion_correr as rr) for their helpers; changes
none of their results (values are set on w only inside this process).

  blender -b --factory-startup --python animacion_sentarse.py -- m|f [nosim] [cerca] [video] [export]
  blender -b --factory-startup --python animacion_sentarse.py -- mvsf      (side by side, after both videos)
Writes salida/Animaciones/sentarse_<m|f>/ (ignored by git); encode videos with animacion_encode.py.
"""
import math
import os
import shutil
import sys
import time

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402
from mathutils import Euler, Matrix, Vector  # noqa: E402
from mathutils.kdtree import KDTree  # noqa: E402

import animacion_caminata_ik as w  # noqa: E402
import animacion_correr as rr  # noqa: E402

ap, pg, fl, fll = w.ap, w.pg, w.fl, w.fll
ANIM = os.path.join(ap.OUT, "..", "Animaciones")
FPS = 30
SD = (("L", "Left", 1.0), ("R", "Right", -1.0))
KEYED = w.KEYED
FLAT = dict(Thumb=(-6, -2, 0), Index=(4, 6, 3), Middle=(4, 6, 3), Ring=(5, 7, 4), Little=(6, 8, 5))   # hand on the floor
# (thumb 2/4/2 hung under the palm: the hand stood on its thumb tip with the palm 9 mm up)
RELAX = dict(w.FINGER_CURL)          # the walk's relaxed hand (deg per joint)
FOREARM_TWIST = 0.6                  # share of the hand's twist about the forearm taken by the forearm
FLOOR_GAP = dict(seat=0.001, foot=0.0005, hand=0.0015, knee=0.001)   # lowest vertex over the floor (m)
LAP_GAP = 0.010                      # palm over the thigh's top (skin, cuisse) for the cloth between
KNEE_REST_GAP = 0.004                # forearm (with its vambrace) over the knee cop
LAG = dict(hd=4.0, nk=3.0, uc=1.5, ch=0.7, sh=2.0, cu=4.0, hol=2.0, hpl=1.0, epl=1.5, aa=2.0)   # overlap: frames these
# channels trail (0 at both ends); v1 (hd 3, nk 2, uc 1, sh 1.5, cu 3, no hands) read as stiff
LOOP = 180                           # idle loop frames (6 s: two breaths, one slow look round)

R = {}                               # reference (standing) measurements, per run
BODY_RIG = [None]
MESH = [None]


# ------------------------------------------------------------------ small math

def eul(a):
    """(pitch about X, roll about Y, yaw about Z) in deg -> world rotation Rz Ry Rx. +pitch tips the top
    forward (-Y), +roll tips it to the character's left (+X), +yaw turns the front toward the left."""
    return Euler([math.radians(x) for x in a], "XYZ").to_matrix()


def deg_eul(M, compat=None):
    e = M.to_euler("XYZ", compat) if compat else M.to_euler("XYZ")
    return tuple(math.degrees(x) for x in e)


def mono(ts, vs, t):
    """Monotone cubic (Fritsch-Butland) through (ts, vs), zero slope at both ends; flat stays flat."""
    n = len(ts)
    if t <= ts[0]:
        return vs[0]
    if t >= ts[-1]:
        return vs[-1]
    i = max(k for k in range(n - 1) if ts[k] <= t)
    d = [(vs[k + 1] - vs[k]) / (ts[k + 1] - ts[k]) for k in range(n - 1)]

    def slope(k):
        if k == 0 or k == n - 1:
            return 0.0
        d0, d1 = d[k - 1], d[k]
        if d0 * d1 <= 0:
            return 0.0
        h0, h1 = ts[k] - ts[k - 1], ts[k + 1] - ts[k]
        return 3 * (h0 + h1) / ((2 * h1 + h0) / d0 + (h1 + 2 * h0) / d1)
    h = ts[i + 1] - ts[i]
    s = (t - ts[i]) / h
    return w.herm(vs[i], vs[i + 1], slope(i) * h, slope(i + 1) * h, s)


def flow(ts, vs, t):
    """Monotone cubic like mono, but the slope at an inner key is the h-weighted mean of its two sides, cut to
    3x the smaller (Fritsch-Carlson): no overshoot, holds stay exact, and a channel keeps its speed through a
    key instead of nearly stopping there (mono's harmonic mean nearly stopped every channel at every key)."""
    n = len(ts)
    if t <= ts[0]:
        return vs[0]
    if t >= ts[-1]:
        return vs[-1]
    i = max(k for k in range(n - 1) if ts[k] <= t)
    d = [(vs[k + 1] - vs[k]) / (ts[k + 1] - ts[k]) for k in range(n - 1)]

    def slope(k):
        if k == 0 or k == n - 1:
            return 0.0
        d0, d1 = d[k - 1], d[k]
        if d0 * d1 <= 0:
            return 0.0
        h0, h1 = ts[k] - ts[k - 1], ts[k + 1] - ts[k]
        m = (h1 * d0 + h0 * d1) / (h0 + h1)
        return math.copysign(min(abs(m), 3 * abs(d0), 3 * abs(d1)), m)
    h = ts[i + 1] - ts[i]
    s = (t - ts[i]) / h
    return w.herm(vs[i], vs[i + 1], slope(i) * h, slope(i + 1) * h, s)


# channels that pass through keys that do not name them (the trunk, poles, curls, a free hand in the chest
# frame); the rest are contacts and hold until a key changes them. v1 held everything: the hips stopped 8
# frames in mid-air at the squat because a hands-only key (46) froze them
FREE = ("hip", "pr", "sp", "ch", "uc", "nk", "hd", "sh_", "kp_", "cu_", "ep_", "hpl", "hol", "epl", "hp_")
# (the palm target too, not its turn: a free palm turn bent a planted hand 8 cm into the floor; a hand going to the floor was held in the air by a key naming only the other hand and
# then dropped 11 cm in a frame, the "tremor" the author saw at second 1; a planted hand is given the same value
# at both ends of its stay, so it still holds exactly)


class Track:
    """Keys [(frame, {channel: tuple})]; the first key has every channel, later ones only what changes (the
    rest is held). at(t) gives the descriptor at frame t with LAG applied (lag fades to 0 at both ends)."""

    def __init__(self, keys):
        merged = {}                    # keys in any order; two at one frame are merged (later wins)
        for f, d in keys:
            merged.setdefault(f, {}).update(d)
        keys = sorted(merged.items())
        self.frames = [f for f, _ in keys]
        self.given = [set(d) for _, d in keys]
        full, cur = [], {}
        for _, d in keys:
            cur = dict(cur, **{k: tuple(v) if hasattr(v, "__len__") else (v,) for k, v in d.items()})
            full.append(cur)
        self.names = list(full[0])
        self.vals = {n: [k[n] for k in full] for n in self.names}
        for n in self.names:
            if n.startswith("ho"):
                self.vals[n] = continuous(self.vals[n])
        self.N = self.frames[-1]
        self.local = False
        last = len(self.frames) - 1
        self.skip = {n: {k for k in range(1, last) if n not in self.given[k]} for n in self.names
                     if n.startswith(FREE)}

    def localize(self, rig):
        """Each key's hand targets also in the frame of that key's UpperChest (hpl, hol, epl): a free hand
        (hs 1) is interpolated there and so moves with the trunk between keys; a contact (hs 0) in the world.
        World keys alone left the hands behind while the body went down (the arm missed by 15-30 cm)."""
        new = {}
        keep, was = dict(SWIVEL_PREV), TRACKING[0]
        SWIVEL_PREV.clear()
        TRACKING[0] = True           # keys in order, each swivel searched near the key before (chosen key by key
        # anywhere, two neighbour keys could have the elbow on opposite sides: it turned 80 deg in 2 frames)
        for k in range(len(self.frames)):
            d = {n: self.vals[n][k] for n in self.names}
            pose(rig, d)
            P = rig.pose.bones
            touch = self.touching(rig)
            for s, sd, _ in SD:            # the key's arm as solved: hand on its forearm, swivel
                new.setdefault("tc_" + s, []).append((float(touch[s]),))
                aa = arm_angles(sd, *(dev(P[sd + b]) for b in ("UpperArm", "LowerArm", "Hand")))
                lim = (WRIST["sup"], WRIST["flex"], (-WRIST["radial"], WRIST["ulnar"]))
                new.setdefault("aa_" + s, []).append(tuple(min(max(v, lo_), hi_) for v, (lo_, hi_) in
                                                           zip((aa[0], aa[2], aa[3]), lim)))
                new.setdefault("sw_" + s, []).append((SWIVEL.get(sd, 0.0),))
            M = rig.pose.bones["UpperChest"].matrix.copy()
            Mi, M3i = M.inverted(), M.to_3x3().inverted()
            for s, _, _ in SD:
                # a free hand held over a key is held in the chest frame (held in the world, standing up it was
                # left at knee height: the arms missed by 10 cm)
                hold = k > 0 and d["hs_" + s][0] > 0.5 and "hp_" + s not in self.given[k]
                if hold:
                    for c in ("hpl_", "hol_", "epl_"):
                        new[c + s].append(new[c + s][-1])
                        self.skip.setdefault(c + s, set()).add(k)
                    self.vals["hp_" + s][k] = tuple(M @ Vector(new["hpl_" + s][-1]))
                    self.vals["ho_" + s][k] = deg_eul(M.to_3x3() @ eul(new["hol_" + s][-1]))
                    self.vals["ep_" + s][k] = tuple(M.to_3x3() @ Vector(new["epl_" + s][-1]))
                    continue
                new.setdefault("hpl_" + s, []).append(tuple(Mi @ Vector(d["hp_" + s])))
                new.setdefault("hol_" + s, []).append(deg_eul(M3i @ eul(d["ho_" + s])))
                new.setdefault("epl_" + s, []).append(tuple(M3i @ Vector(d["ep_" + s])))
        SWIVEL_PREV.clear()
        SWIVEL_PREV.update(keep)
        TRACKING[0] = was
        for s, _, _ in SD:
            self.vals["ho_" + s] = continuous(self.vals["ho_" + s])
        for n, v in new.items():
            self.vals[n] = continuous(v) if n.startswith("ho") else v
            if n not in self.names:
                self.names.append(n)
        # per hand and key segment: held (a contact that stays: world or knee frame) or in the air
        cs = ("hp_", "ho_", "hk_", "ko_", "kr_", "hs_")
        tc = self.vals.pop("tc_L"), self.vals.pop("tc_R")
        self.names = [n for n in self.names if not n.startswith("tc_")]
        tc = dict(L=tc[0], R=tc[1])
        self.held = {s: [tc[s][k][0] > 0.5 and tc[s][k + 1][0] > 0.5 and self.vals["hs_" + s][k][0] < 0.5 and all(
            max(abs(a - b) for a, b in zip(self.vals[c + s][k], self.vals[c + s][k + 1])) < 1e-6 for c in cs)
            for k in range(len(self.frames) - 1)] for s, _, _ in SD}
        self.local = True

    @staticmethod
    def touching(rig):
        """Per hand: is the hand or its forearm within TOUCH of the floor or of a leg (skin, armour)?"""
        mesh = MESH[0]
        if mesh is None:
            return dict(L=True, R=True)
        legs = []
        for o in mesh.objs:
            idx = np.nonzero(np.isin(mesh.dom[o.name], [sd + b for sd in ("Left", "Right")
                                                        for b in ("UpperLeg", "LowerLeg", "Foot")]))[0]
            if len(idx):
                legs.append(mesh.co(o)[idx])
        L = np.concatenate(legs)
        kd = KDTree(len(L))
        for i, p_ in enumerate(L):
            kd.insert(Vector(p_), i)
        kd.balance()
        out = {}
        for s, sd, _ in SD:
            pts = np.concatenate([mesh.co(o)[np.nonzero(np.isin(mesh.dom[o.name], [sd + "LowerArm", sd + "Hand"]))[0]]
                                  for o in mesh.objs])
            out[s] = bool(pts[:, 2].min() < R["floor"] + TOUCH or
                          any(kd.find(Vector(p_))[2] < TOUCH for p_ in pts[::3]))
        return out

    def at(self, t):
        out = {}
        for n in self.names:
            lag = LAG.get(n[:3], LAG.get(n[:2], 0.0)) if self.N > self.frames[0] else 0.0
            tt = t - lag * math.sin(math.pi * (t - 1) / (self.N - 1)) if lag else t
            vs = self.vals[n]
            if n.startswith(FREE):
                ks = [k for k in range(len(vs)) if k not in self.skip.get(n, ())]
                fr, vs = [self.frames[k] for k in ks], [vs[k] for k in ks]
                out[n] = tuple(flow(fr, [v[i] for v in vs], tt) for i in range(len(vs[0])))
            else:
                out[n] = tuple(flow(self.frames, [v[i] for v in vs], tt) for i in range(len(vs[0])))
        if self.local and len(self.frames) > 1:
            # weight of the forearm-relative hand: 1 in the air, faded in and out (smoothstep over 40 % of the
            # segment) where the hand leaves or reaches a held contact or a clip end
            i = min(max(k for k in range(len(self.frames)) if self.frames[k] <= max(t, self.frames[0])),
                    len(self.frames) - 2)
            u = (t - self.frames[i]) / (self.frames[i + 1] - self.frames[i])
            sm = lambda x: x * x * (3 - 2 * x)  # noqa: E731
            for s, _, _ in SD:
                h = self.held[s]
                if h[i]:
                    wv = 0.0
                else:
                    wv = 1.0
                    if i == 0 or h[i - 1]:
                        wv *= sm(min(1.0, max(0.0, u) / 0.4))
                    if i == len(h) - 1 or h[i + 1]:
                        wv *= sm(min(1.0, max(0.0, 1 - u) / 0.4))
                out["rw_" + s] = (wv,)
        return out


def V(*a):
    return Vector(a)


def continuous(eulers):
    """Euler triples (deg) re-read key to key with the previous as reference (no 360 jumps between keys)."""
    out, prev = [], None
    for e in eulers:
        m = eul(e)
        x = m.to_euler("XYZ", prev) if prev else m.to_euler("XYZ")
        prev = x
        out.append(tuple(math.degrees(a) for a in x))
    return out


# ------------------------------------------------------------------ bones

def dev(pb):
    """World rotation of a pose bone relative to its rest."""
    return pb.matrix.to_3x3() @ pb.bone.matrix_local.to_3x3().inverted()


def turn_body(pb, a):
    """Turn pb about its head by eul(a) in its parent's body frame (pitch = the body's own forward bend)."""
    if not any(a):
        return
    D = dev(pb.parent)
    w.about(pb, pb.head.copy(), D @ eul(a) @ D.inverted())


FINGER_FIX = {"Left": {}, "Right": {}}     # extra proximal curl per finger (deg) for the floor hand, measured


def fingers(rig, sd, k):
    """w.relax_hands for one side with a curl k: 0 = flat on the floor, 1 = the walk's relaxed hand. A flat
    hand takes FINGER_FIX (each fingertip set on the floor), faded out as it curls."""
    P = rig.pose.bones
    sgn = 1.0 if sd == "Left" else -1.0
    n = Vector((0, 0, -1))
    kk = max(0.0, min(1.0, k))
    mid = (P[sd + "MiddleDistal"].head - P[sd + "MiddleProximal"].head).normalized()
    for fg in ("Index", "Ring", "Little"):
        b = P[sd + fg + "Proximal"]
        d = (P[sd + fg + "Distal"].head - b.head).normalized()
        ang = math.atan2(d.cross(mid).dot(n), d.dot(mid))
        w.about(b, b.head.copy(), Matrix.Rotation(ang * (0.15 + 0.5 * kk), 3, n))
    th = P[sd + "ThumbProximal"]
    w.about(th, th.head.copy(), Matrix.Rotation(math.radians(-6 + 24 * kk) * -sgn, 3, n))
    for fg in RELAX:
        b = [P[sd + fg + j] for j in w.JOINTS]
        axis = (b[2].head - b[0].head).normalized().cross(n).normalized()
        fix = FINGER_FIX[sd].get(fg, 0.0) * max(0.0, 1.0 - 2.0 * k)
        for j, (pb, a0, a1) in enumerate(zip(b, FLAT[fg], RELAX[fg])):
            w.about(pb, pb.head.copy(), Matrix.Rotation(math.radians(a0 + (a1 - a0) * k + (fix if j == 0 else 0)),
                                                        3, axis))


def arms_down(rig):
    pg.pose_arms_down(rig, 1.0)
    for s in (1, -1):
        pg.side(rig, s, "UpperArm", (0, 1, 0), -R["arm_open"])


def hinge_sign(S, E, W, axis):
    """+1 / -1: which side of the shoulder-wrist (hip-ankle) line the middle joint goes for a bend about axis,
    as seen against t x axis (fixed by geometry, so it holds after the swing; a straight limb has no side)."""
    W2 = E + Matrix.Rotation(0.5, 3, axis) @ (W - E)
    t = (W2 - S).normalized()
    e = (E - S) - t * (E - S).dot(t)
    return 1.0 if e.dot(t.cross(axis)) > 0 else -1.0


def two_bone(rig, b0, b1, b2, target, pole, front, length):
    """Bend b1 about its hinge (sense: b2 moves toward `front`) to the target distance, swing b0 onto the
    target, turn about the b0-target line until the middle joint points at the pole (by the hinge). Returns
    the hinge-side twist applied (deg)."""
    S, E, W = b0.head.copy(), b1.head.copy(), b2.head.copy()
    axis = (E - S).cross(front)
    if axis.length < 1e-6:
        axis = (E - S).orthogonal()
    axis.normalize()
    if (Matrix.Rotation(0.1, 3, axis) @ (W - E) - (W - E)).dot(front) < 0:
        axis = -axis
    sgn = hinge_sign(S, E, W, axis)
    d = min((target - S).length, length - 1e-4)
    lo_b, hi_b = 0.0, math.radians(165)
    for _ in range(40):
        mid = (lo_b + hi_b) / 2
        dist = (E + Matrix.Rotation(mid, 3, axis) @ (W - E) - S).length
        lo_b, hi_b = (mid, hi_b) if dist > d else (lo_b, mid)
    w.about(b1, E, Matrix.Rotation(lo_b, 3, axis))
    Q = (b2.head - S).rotation_difference(target - S).to_matrix()
    w.about(b0, S, Q)
    t = (target - S).normalized()
    e = sgn * t.cross(Q @ axis)
    want = Vector(pole) - t * Vector(pole).dot(t)
    if want.length > 1e-6 and e.length > 1e-6:
        e, want = e.normalized(), want.normalized()
        ang = math.atan2(e.cross(want).dot(t), e.dot(want))
        w.about(b0, S, Matrix.Rotation(ang, 3, t))
        return math.degrees(ang)
    return 0.0


REACH_SOFT = (0.97, 0.025)   # past 0.97 of the arm a target is eased in (tanh, up to 0.995): a hand reaching for
                             # the floor before it is in reach stretches toward it instead of the IK failing


WRIST = dict(sup=(-75.0, 80.0), flex=(-100.0, 80.0), radial=20.0, ulnar=30.0)   # human range from the rest pose
# (T, palms down, elbow crease forward = the forearm's neutral, thumb ahead): supination of the forearm against
# the upper arm, wrist flexion (+ toward the palm; -85: a palm flat under the body's weight, like a push-up),
# radial and ulnar deviation (deg); -100 flexion: a palm flat on the floor under the body
POLE_SOFT = 6.0      # deg of elbow swivel that cost like 1 deg of wrist past its range
TOUCH = 0.015        # a hand (or its forearm) this close to a leg or the floor at a key is a contact there (m)
SWIVEL = {}          # last swivel applied per arm (deg)
SWIVEL_STEP = 9      # most the elbow may swivel from one frame to the next (deg, +3 of refinement); 24 let it
# jump 14 cm in a frame
SWIVEL_PREV = {}     # while building a clip frame by frame: last frame's swivel per arm, searched around (the
# best swivel anywhere jumped between two answers: arms turned 100-200 deg in 1-3 frames)


def twist_about(q, a):
    """Twist (deg, -180..180) of quaternion q about unit axis a, and q's remaining swing in the twisted frame."""
    tw = 2 * math.atan2(Vector(q[1:]).dot(a), q.w)
    from mathutils import Quaternion
    qt = Quaternion(a, tw)
    return (math.degrees(tw) + 180) % 360 - 180, qt.inverted() @ q


def arm_angles(sd, Du, Dl, Dh):
    """(supination, wrist twist, flexion, ulnar deviation) in deg from the rest, for the world turns from rest
    of upper arm, forearm and hand (3x3). Twist and swing by swing-twist, the wrist swing taken in the
    forearm's twisted frame."""
    c = R[sd]
    sgn = 1.0 if sd == "Left" else -1.0
    a0, f0 = c["fa_axis"], c["fdir"]
    tw_e, _ = twist_about((Du.inverted() @ Dl).to_quaternion(), a0)
    tw_h, qs = twist_about((Dl.inverted() @ Dh).to_quaternion(), a0)
    fd = qs @ f0
    n0 = Vector((0, 0, -1))
    lat = f0.cross(n0)
    flex = math.degrees(math.atan2(fd.dot(n0), fd.dot(f0)))
    uln = sgn * math.degrees(math.asin(max(-1.0, min(1.0, fd.dot(lat)))))
    return -sgn * (tw_e + tw_h), tw_h, flex, uln


def wrist_excess(ang):
    sup, _, flex, uln = ang
    e = 0.0
    for v, (lo, hi) in ((sup, WRIST["sup"]), (flex, WRIST["flex"]), (uln, (-WRIST["radial"], WRIST["ulnar"]))):
        e += max(0.0, lo - v) ** 2 + max(0.0, v - hi) ** 2
    return e


def swivel(rig, sd, up, lo, target, Rd, rel=None, pole=None):
    """Turn the arm about the shoulder-wrist line to the elbow direction that keeps the forearm twist and the
    wrist inside the human range for the wanted hand turn Rd, staying near the pole (POLE_SOFT, weighed by how
    well the pole is defined: one near the shoulder-wrist line has no side). While building a clip the search
    stays near last frame's elbow direction in the world. v1 took the pole as given: the wrist reached 100 deg
    of extension and 110 of deviation and the arms flipped 100-150 deg in a frame (the 'twisted arms')."""
    if os.environ.get("SIT_NOSWIVEL"):
        SWIVEL[sd] = 0.0
        return 0.0
    S = up.head.copy()
    t = (target - S).normalized()
    Du, Dl = dev(up), dev(lo)
    E = lo.head - S
    e0 = (E - t * E.dot(t)).normalized()          # elbow side as the pole solution left it
    p = Vector(pole) if pole is not None else e0
    pw = (p - t * p.dot(t)).length / max(p.length, 1e-9)
    pp = (p - t * p.dot(t)).normalized() if pw > 1e-6 else e0

    def side(a):
        return math.degrees(math.atan2(e0.cross(pp).dot(t), e0.dot(pp)))
    a_pole = side(0)                              # where the pole points, from the current solution (~0)

    def cost(a):
        Q = Matrix.Rotation(math.radians(a), 3, t)
        d = (a - a_pole + 180) % 360 - 180
        return wrist_excess(arm_angles(sd, Q @ Du, Q @ Dl, Rd)) + (pw * d / POLE_SOFT) ** 2
    prev = SWIVEL_PREV.get(sd)
    if prev is None:
        best, st = min(range(-120, 121, 6), key=cost), 6.0
    else:
        pv = prev - t * prev.dot(t)
        a0 = math.degrees(math.atan2(e0.cross(pv).dot(t), e0.dot(pv))) if pv.length > 1e-6 else 0.0
        best, st = min((a0 + x for x in range(-SWIVEL_STEP, SWIVEL_STEP + 1, 3)), key=cost), 3.0
    a, b = best - st, best + st
    for _ in range(18):                       # golden section: a continuous answer, not the grid
        m1, m2 = a + 0.382 * (b - a), a + 0.618 * (b - a)
        a, b = (a, m2) if cost(m1) < cost(m2) else (m1, b)
    ang = (a + b) / 2
    SWIVEL[sd] = ang
    if TRACKING[0]:
        SWIVEL_PREV[sd] = Matrix.Rotation(math.radians(ang), 3, t) @ e0
    if abs(ang) > 1e-3:
        w.about(up, S, Matrix.Rotation(math.radians(ang), 3, t))
    return rel[0] if rel is not None else 0.0


HANG = dict(sup=-45.0, flex=40.0, uln=10.0)     # a hand hanging off a forearm at rest on the knee (deg)
KNEE_LIFT = 0.015   # palm over the knee cop when pushing on it (m; the fingers went 25-30 mm into the cop)
KNEE_PUSH = (-55.0, 8.0, 5.0)     # hand on the knee (supination, flexion, ulnar deviation): turned in the knee
# frame it needed up to 129 deg of wrist and 107 of supination, and spun 175 deg in a frame letting go


SOFT_EDGE = 10.0     # deg before a range end where the soft limit starts to ease


def soft_range(v, lo, hi, m=SOFT_EDGE):
    """v kept inside lo..hi: unchanged up to m before an end, then eased (tanh) so it never passes it."""
    if v > hi - m:
        return hi - m + m * math.tanh((v - hi + m) / m)
    if v < lo + m:
        return lo + m - m * math.tanh((lo + m - v) / m)
    return v


def hand_from_forearm(sd, Du, Dl, sup, flex, uln=0.0):
    """World turn from rest of a hand set on its forearm (Du, Dl: upper arm and forearm turns from rest) by
    supination, wrist flexion and ulnar deviation (arm_angles' terms; arm_angles reads them back)."""
    from mathutils import Quaternion
    c = R[sd]
    sgn = 1.0 if sd == "Left" else -1.0
    a0, f0 = c["fa_axis"], c["fdir"]
    n0 = Vector((0, 0, -1))
    tw_e, _ = twist_about((Du.inverted() @ Dl).to_quaternion(), a0)
    tw_h = math.radians(-sgn * sup - tw_e)
    qs = Quaternion(f0.cross(n0), math.radians(flex)) @ Quaternion(n0, math.radians(-sgn * uln))
    return Dl @ (Quaternion(a0, tw_h) @ qs).to_matrix()


def solve_arm(rig, sd, palm, Rd, pole, soft=True, rel=None, guard=0.0):
    """Two-bone IK to the palm, swivel, then the hand turn: Rd (world), or with rel = (weight, (sup, flex, uln),
    swivel) a hand in the air turned on its forearm by angles interpolated between its keys (rel weight 1).
    Interpolated in the world, a hand between keys spun 100-150 deg about the forearm in a few frames."""
    P = rig.pose.bones
    up, lo, hd = P[sd + "UpperArm"], P[sd + "LowerArm"], P[sd + "Hand"]
    target = Vector(palm) - Rd @ R[sd]["palm_off"]
    L = R[sd]["arm_len"]
    v = target - up.head
    a0, a1 = REACH_SOFT[0] * L, REACH_SOFT[1] * L
    if soft and v.length > a0:
        target = up.head + v.normalized() * (a0 + a1 * math.tanh((v.length - a0) / a1))
    front = dev(P["UpperChest"]) @ Vector((0, -1, 0))
    if os.environ.get("SIT_DEBUG") and (target - up.head).length > L + 0.08:
        print("  far %s: shoulder %s target %s (%.3f m, arm %.3f)" % (sd, tuple(round(x, 3) for x in up.head),
              tuple(round(x, 3) for x in target), (target - up.head).length, L))
    two_bone(rig, up, lo, hd, target, pole, front, L)
    wr = swivel(rig, sd, up, lo, target, Rd, rel, pole)
    if guard > 1e-4:               # a hand pushing on its knee: turned from its forearm, not the knee frame
        Rk = hand_from_forearm(sd, dev(up), dev(lo), *KNEE_PUSH)
        Rd = Rd.to_quaternion().slerp(Rk.to_quaternion(), guard).to_matrix()
    if wr > 1e-4:
        Rr = hand_from_forearm(sd, dev(up), dev(lo), *rel[1])
        Rd = Rd.to_quaternion().slerp(Rr.to_quaternion(), wr).to_matrix()
    # last guard, a hand in the air or on the knee (guard 1): forearm twist and wrist eased back inside the
    # human range (a hand on the knee asked for 129 deg of wrist extension while standing up); a hand flat on
    # the floor or the lap keeps its calibrated turn (eased, its fingers went 6-22 mm into the floor)
    guard = max(guard, wr)
    Du, Dl = dev(up), dev(lo)
    sup, _, flex, uln = arm_angles(sd, Du, Dl, Rd)
    lim = (WRIST["sup"], WRIST["flex"], (-WRIST["radial"], WRIST["ulnar"]))
    soft = tuple(soft_range(v, lo_, hi_) for v, (lo_, hi_) in zip((sup, flex, uln), lim))
    if guard > 1e-4 and max(abs(a - b) for a, b in zip(soft, (sup, flex, uln))) > 0.05:
        Rd = Rd.to_quaternion().slerp(hand_from_forearm(sd, Du, Dl, *soft).to_quaternion(), guard).to_matrix()
        STATS["wrist_eased"] = STATS.get("wrist_eased", 0) + 1
    want = Rd @ R[sd]["hand_rest"]
    q = (want @ hd.matrix.to_3x3().inverted()).to_quaternion()
    a = (hd.head - lo.head).normalized()
    phi = 2 * math.atan2(Vector(q[1:]).dot(a), q.w)
    phi = (phi + math.pi) % (2 * math.pi) - math.pi
    w.about(lo, lo.head.copy(), Matrix.Rotation(phi * FOREARM_TWIST, 3, a))
    hd.matrix = Matrix.Translation(hd.head) @ want.to_4x4()
    bpy.context.view_layer.update()
    return (hd.head - target).length


def foot_ankle(s, sd, o, fr):
    """Ankle for a foot moved by offset o and turned by fr = (pitch, roll, yaw) from the standing pose, the
    whole turn about the contact that stays: the outer edge of the heel (toes up; a foot lying out rolls onto it)
    or the toe joint itself (heel up; the toes turn back flat about it). The first try turned roll and yaw about
    the sole under the ankle (planted heel slid 23 mm) and pitched about the floor under the toe joint (toe box
    3 mm into the floor). Keep roll and yaw at 0 where the pitch changes sign (the pivot jumps there)."""
    c = R[sd]
    if w.PIVOT == "ankle":          # the heeled feet roll onto their tops when kneeling: keys give the ankle
        return c["ankle"] + Vector(o)
    piv = c["ball"] if fr[0] > 0 else c["heel"]
    return piv + Vector(o) + eul(fr) @ (c["ankle"] - piv)


def foot_floor(sd, ankle, fr, tf, planted):
    """Height correction of the ankle so the foot's lowest rigid point is at the floor + FLOOR_GAP['foot']:
    always up if it would go under, and down onto the floor by the planted weight (FOOT_GUARD). A fixed pivot
    could not follow a heel rolling 50 deg onto its back: the heel floated 5-12 mm or went under."""
    c = R[sd]
    Rr = np.array(eul(fr))
    A = np.array(ankle)
    a0 = np.array(c["ankle"])
    pts = (c["foot_pts"] - a0) @ Rr.T + A
    t0 = np.array(c["ball"])
    T = (t0 - a0) @ Rr.T + A
    Rt = np.array(Matrix.Rotation(math.radians(tf), 3, eul(fr) @ Vector((1, 0, 0))) @ eul(fr))
    tp = (c["toe_pts"] - t0) @ Rt.T + T
    low = min(pts[:, 2].min(), tp[:, 2].min()) if len(tp) else pts[:, 2].min()
    need = R["floor"] + FLOOR_GAP["foot"] - low
    return need if need > 0 else need * planted


def solve_leg(rig, s, sd, d, extra=0.0):
    P = rig.pose.bones
    up, lo, ft, to = (P[sd + n] for n in ("UpperLeg", "LowerLeg", "Foot", "Toes"))
    fr = d["fr_" + s]
    target = foot_ankle(s, sd, d["fo_" + s], fr)
    target.z += foot_floor(sd, target, fr, d["tf_" + s][0], d["pl_" + s][0]) + extra
    front = dev(P["Hips"]) @ Vector((0, -1, 0))
    pole = Vector(d["kp_" + s])
    kw = d["kw_" + s][0]
    if kw > 0:
        pole = pole.lerp(Vector(d["kn_" + s]) - up.head, kw)
    # the knee bends with the ankle going back: two_bone moves b2 toward `front`, so pass the back
    tw = two_bone(rig, up, lo, ft, target, pole, -front, R[sd]["leg_len"])
    Rf = eul(fr) @ R[sd]["foot"]
    ft.matrix = Matrix.Translation(ft.head) @ Rf.to_4x4()
    bpy.context.view_layer.update()
    to.matrix_basis = R[sd]["toes_basis"]
    bpy.context.view_layer.update()
    w.about(to, to.head.copy(), Matrix.Rotation(math.radians(d["tf_" + s][0]), 3, eul(fr) @ Vector((1, 0, 0))))
    return (ft.head - target).length, tw


def pin_knees(rig, d):
    """Slide the pelvis in the floor plane so every pinned hip joint is a thigh from its knee, or as near as the
    height allows (horizontal residual: a knee out of reach below the hip pulls the hip over it, no further).
    Solved at full weight (Gauss-Newton, 4 cm steps, PIN_SLIDE in all), then the slide is taken at the pins'
    weight. v1 solved at partial weight with a fixed regulariser: a pin of weight 0.05 got the whole slide
    and the unreachable distance pushed on (the hips jumped 31 cm in a frame as a knee came down). Returns the
    largest distance error left at full weight (m)."""
    P = rig.pose.bones
    pins = [(sd, d["kw_" + s][0], Vector(d["kn_" + s])) for s, sd, _ in SD if d["kw_" + s][0] > 1e-4]
    if not pins:
        return 0.0
    kmax = max(kw for _, kw, _ in pins)
    M0 = P["Hips"].matrix.copy()
    moved = np.zeros(2)
    err = 0.0
    for _ in range(12):
        A = np.zeros((2, 2))
        b = np.zeros(2)
        err = 0.0
        for sd, kw, K in pins:
            v = P[sd + "UpperLeg"].head - K
            hz = math.hypot(v.x, v.y)
            want = math.sqrt(max(0.0, R[sd]["thigh"] ** 2 - v.z ** 2))
            r = hz - want
            j = np.array([v.x, v.y]) / max(hz, 1e-6)
            wgt = kw / kmax
            A += wgt * np.outer(j, j)
            b += wgt * j * r
            err = max(err, abs(v.length - R[sd]["thigh"]) * (kw >= 1 - 1e-6))
        # damped (Levenberg, PIN_DAMP): a light pin moves the hips little; with a tiny damping a pin of weight 0.05
        # beside a full one still got the full slide across it (hips 20 cm in a frame)
        dx = -np.linalg.solve(A + PIN_DAMP * np.eye(2), b)
        n = np.linalg.norm(dx)
        if n > 0.04:                    # damped: undamped steps sent the hips metres away (pins 3.4 m off)
            dx *= 0.04 / n
        left = PIN_SLIDE - np.linalg.norm(moved + dx)
        if left < 0:
            dx = dx * max(0.0, 1 + left / max(np.linalg.norm(dx), 1e-9))
        moved += dx
        P["Hips"].matrix = Matrix.Translation((dx[0], dx[1], 0.0)) @ P["Hips"].matrix
        bpy.context.view_layer.update()
    if kmax < 1 - 1e-6:
        P["Hips"].matrix = Matrix.Translation((moved[0] * kmax, moved[1] * kmax, 0.0)) @ M0
        bpy.context.view_layer.update()
    return err


STATS = dict(arm=0.0, leg=0.0, twist=0.0, pin=0.0)
PIN_SLIDE = 0.15     # most the knee pins may slide the hips in a frame (m)
PIN_DAMP = 0.05      # damping of the pin solve (weights are 0..1)


def pose(rig, d):
    """pose_once, and for a pinned knee (kw 1) the pin's height set so its cop stays on the floor while the leg
    rolls about its knee-ankle line (kneeling on the cop's front, sitting on its side: the knee floated 19 mm)."""
    out = pose_once(rig, d)
    if MESH[0] is not None and min(d["kw_" + s][0] for s, _, _ in SD) < 0.99:
        # a knee coming down (not pinned yet) or leaving the floor may not go under it: hips up by the excess
        low = min(MESH[0].lowest(MESH[0].part("knee_" + s))[0] for s, _, _ in SD if d["kw_" + s][0] < 0.99)
        if low < R["floor"] - 0.0005:
            d = dict(d, hip=(d["hip"][0], d["hip"][1], d["hip"][2] + R["floor"] + FLOOR_GAP["knee"] - low))
            out = pose_once(rig, d)
    pinned = [(s, sd) for s, sd, _ in SD if d["kw_" + s][0] > 0.99 and d.get("pk_" + s, (1.0,))[0] > 0.5]
    if not pinned or MESH[0] is None:
        return out
    d = dict(d)
    for _ in range(3):
        moved = False
        for s, sd in pinned:
            low = MESH[0].lowest(MESH[0].part("knee_" + s))[0]
            need = R["floor"] + FLOOR_GAP["knee"] - low
            if abs(need) > 0.0004:
                k = d["kn_" + s]
                d["kn_" + s] = (k[0], k[1], k[2] + need)
                moved = True
        if not moved:
            break
        out = pose_once(rig, d)
    return out


def pose_once(rig, d):
    """Pose one frame from a descriptor (dict of tuples); returns the largest arm and leg IK miss (m)."""
    P = rig.pose.bones
    pg.reset_pose(rig)
    for s, sd, _ in SD:
        fingers(rig, sd, d["cu_" + s][0])
    arms_down(rig)
    hh = R["hips_head"]
    P["Hips"].matrix = (Matrix.Translation(Vector(d["hip"]) - hh) @ Matrix.Translation(hh) @ eul(d["pr"]).to_4x4()
                        @ Matrix.Translation(-hh) @ R["hips"])
    bpy.context.view_layer.update()
    STATS["pin"] = max(STATS["pin"], pin_knees(rig, d))
    for bone, key in (("Spine", "sp"), ("Chest", "ch"), ("UpperChest", "uc"), ("Neck", "nk"), ("Head", "hd")):
        turn_body(P[bone], d[key])
    for s, sd, _ in SD:
        turn_body(P[sd + "Shoulder"], d["sh_" + s])
    LEGB = ("UpperLeg", "LowerLeg", "Foot", "Toes")
    pre = {sd: {b: P[sd + b].matrix_basis.copy() for b in LEGB} for _, sd, _ in SD}
    lm = max(solve_leg(rig, s, sd, d)[0] for s, sd, _ in SD)
    # the whole lower leg on the floor, as meshed: a leg lying out rests on its calf and greave, not on the
    # heel (the greave went 29 mm under with the rigid foot alone); up if under, down by the planted weight
    if MESH[0] is not None:
        extra = {sd: 0.0 for _, sd, _ in SD}
        for _ in range(3):
            moved = False
            for s, sd, _ in SD:
                low = MESH[0].lowest(MESH[0].leg_part(sd))[0]
                need = R["floor"] + FLOOR_GAP["foot"] - low
                need = need if need > 0 else need * d["pl_" + s][0]
                if abs(need) > 0.0003:
                    extra[sd] += need
                    for b in LEGB:
                        P[sd + b].matrix_basis = pre[sd][b]
                    bpy.context.view_layer.update()
                    lm = max(lm, solve_leg(rig, s, sd, d, extra[sd])[0])
                    moved = True
            if not moved:
                break
    M = P["UpperChest"].matrix.copy()
    am = 0.0
    STATS["arm_side"] = ""
    for s, sd, _ in SD:
        hs = d.get("hs_" + s, (0.0,))[0]
        pw, Rw, ew = Vector(d["hp_" + s]), eul(d["ho_" + s]), Vector(d["ep_" + s])
        if hs > 1e-4 and "hpl_" + s in d:
            M3 = M.to_3x3()
            if os.environ.get("SIT_DEBUG") and s == "L" and abs(d["hip"][2] - 0.5) < 0.003:
                print("  dbg hp %s M@hpl %s hs %.2f chest %s" % (tuple(round(x, 3) for x in d["hp_" + s]),
                      tuple(round(x, 3) for x in M @ Vector(d["hpl_" + s])), hs, tuple(round(x, 3) for x in M.translation)))
            pw = pw.lerp(M @ Vector(d["hpl_" + s]), hs)
            Rw = Rw.to_quaternion().slerp((M3 @ eul(d["hol_" + s])).to_quaternion(), hs).to_matrix()
            ew = ew.lerp(M3 @ Vector(d["epl_" + s]), hs)
        hk = d["hk_" + s][0]
        if hk > 1e-4:          # the hand on its own knee: rides with the shin (pushing on it, resting on it)
            # the knee cop is half thigh, half shin: the hand rides on their average turn (on the shin alone it
            # sank 3 cm into the cop as the knee straightened)
            Dk = dev(P[sd + "UpperLeg"]).to_quaternion().slerp(dev(P[sd + "LowerLeg"]).to_quaternion(), 0.5).to_matrix()
            pw = pw.lerp(P[sd + "LowerLeg"].head + Dk @ Vector(d["ko_" + s]) +
                         Vector((0, 0, CAL.get("knee_lift_" + s, KNEE_LIFT))), hk)
            Rw = Rw.to_quaternion().slerp((Dk @ eul(d["kr_" + s])).to_quaternion(), hk).to_matrix()
        rel = (d["rw_" + s][0], d["aa_" + s], d["sw_" + s][0]) if "rw_" + s in d else None
        ARMB = ("UpperArm", "LowerArm", "Hand")
        pre = {b: P[sd + b].matrix_basis.copy() for b in ARMB}
        m_ = solve_arm(rig, sd, pw, Rw, ew, soft=hs < 0.99, rel=rel, guard=min(1.0, hk))
        lap = FEM_POSE[0] == "seiza" and w.TAG == "f"    # seiza: every hand kept out of the thighs (in the air
        # too: on their way to the lap they crossed the still-high thighs 30 mm)
        if (hk > 0.05 or lap) and MESH[0] is not None and "rw_" + s in d:    # clips' key tracks only: in the idle the
            # pushes (deepest point hopping) shook the arm 10-18 deg a frame; the seated pose is cleared at calibration
            # a hand on the knee may not sink into the leg: out along the way out of the deepest point, again
            for _ in range(2):
                depth, out = hand_depth(sd)
                if depth < 0.002:
                    break
                pw = pw + out * (depth + 0.003)
                for b in ARMB:
                    P[sd + b].matrix_basis = pre[b]
                bpy.context.view_layer.update()
                m_ = solve_arm(rig, sd, pw, Rw, ew, soft=hs < 0.99, rel=rel, guard=min(1.0, hk))
        if m_ > 0.002:
            STATS["arm_side"] += s
        am = max(am, m_)
    STATS["arm"], STATS["leg"] = max(STATS["arm"], am), max(STATS["leg"], lm)
    return am, lm


def hand_depth(sd):
    """Deepest point of a hand (skin, fingers) inside the legs (skin and armour), and the way out from it."""
    from mathutils.bvhtree import BVHTree
    mesh = MESH[0]
    leg_b = [x + b for x in ("Left", "Right") for b in ("UpperLeg", "LowerLeg", "Foot")]
    hand_b = [sd + "Hand"] + [sd + f + j for f in RELAX for j in w.JOINTS]
    deep, way = 0.0, Vector((0, 0, 1))
    trees, pts = [], []
    for o in mesh.objs:
        c = mesh.co(o)
        dom = mesh.dom[o.name]
        keep = np.isin(dom, leg_b)
        polys = [p_.vertices[:] for p_ in o.data.polygons if keep[p_.vertices[0]]]
        if polys:
            trees.append(BVHTree.FromPolygons([Vector(p_) for p_ in c], polys))
        idx = np.nonzero(np.isin(dom, hand_b))[0]
        if len(idx):
            pts.append(c[idx][::2])
    for p_ in np.concatenate(pts):
        v = Vector(p_)
        for t in trees:
            loc, _, _, dist = t.find_nearest(v, 0.04)
            if loc is not None and dist > deep and inside_rays(t, v):
                deep, way = dist, (loc - v).normalized()
    return deep, way


def bases_of(rig):
    return {n: rig.pose.bones[n].matrix_basis.copy() for n in KEYED}


# ------------------------------------------------------------------ the standing reference

def capture(rig, boot):
    """Standing pose (heels for the female; arms down a little open): everything the descriptors refer to."""
    pg.reset_pose(rig)
    rest = {pb.name: pb.bone.matrix_local.copy() for pb in rig.pose.bones}
    for s, sd, _ in SD:
        fingers(rig, sd, 1.0)
    arms_down(rig)
    if w.HEELS:
        fl.heel(rig)
    P = rig.pose.bones
    R["hips"] = P["Hips"].matrix.copy()
    R["hips_head"] = P["Hips"].head.copy()
    R["basis"] = bases_of(rig)
    ev = boot.evaluated_get(bpy.context.evaluated_depsgraph_get())
    pts = [boot.matrix_world @ v.co for v in ev.to_mesh().vertices]
    ev.to_mesh_clear()
    floor_z = min(p.z for p in pts)
    for s, sd, sgn in SD:
        a = P[sd + "Foot"].head.copy()
        floor = [p for p in pts if p.x * a.x > 0 and p.z < floor_z + 0.004]
        back = [p for p in floor if p.y > a.y]
        heel_y = max(p.y for p in back) - 0.01 if not w.HEELS else sum(p.y for p in back) / len(back)
        toes = P[sd + "Toes"].head.copy()
        hand = P[sd + "Hand"]
        palm_rest = (rest[sd + "Hand"].translation * 0.45 + rest[sd + "MiddleProximal"].translation * 0.55)
        h, k = P[sd + "UpperLeg"].head.copy(), P[sd + "LowerLeg"].head.copy()
        S_, E_, W_ = (rest[sd + n].translation for n in ("UpperArm", "LowerArm", "Hand"))
        R[sd] = dict(
            ankle=a, heel=Vector((a.x + sgn * w.HEEL_HALF, heel_y, floor_z)), ball=toes.copy(),
            sole=Vector((a.x, a.y, floor_z)), tip=Vector((a.x, min(p.y for p in floor), floor_z)),
            foot=P[sd + "Foot"].matrix.to_3x3(), foot4=P[sd + "Foot"].matrix.copy(), toes4=P[sd + "Toes"].matrix.copy(),
            toes_basis=P[sd + "Toes"].matrix_basis.copy(), shin_dev=dev(P[sd + "LowerLeg"]),
            hip=h, thigh=(k - h).length, leg_len=(k - h).length + (a - k).length,
            arm_len=(E_ - S_).length + (W_ - E_).length, fa_axis=(W_ - E_).normalized(),
            hand_rest=rest[sd + "Hand"].to_3x3(), palm_off=palm_rest - rest[sd + "Hand"].translation,
            hand_now=hand.matrix.to_3x3(), palm=hand.head + dev(hand) @ (palm_rest - rest[sd + "Hand"].translation),
            elbow=dev(P[sd + "UpperArm"]) @ Vector((0, 1, 0)),
            fdir=(rest[sd + "MiddleProximal"].translation - rest[sd + "Hand"].translation).normalized(),
            ankle_ang=math.degrees((a - k).angle(a - toes)))
        print("%s: ankle %s heel y %.3f ball y %.3f tip y %.3f; thigh %.3f leg %.3f arm %.3f" % (
            sd, tuple(round(x, 3) for x in a), heel_y, toes.y, R[sd]["tip"].y, R[sd]["thigh"], R[sd]["leg_len"],
            R[sd]["arm_len"]))
    R["floor"] = floor_z
    print("boot sole at z %.4f m, hips head %s" % (floor_z, tuple(round(x, 3) for x in R["hips_head"])))
    # rigid points of each foot (boot and skin 95 % on Foot or Toes), in the standing pose: the foot's height is
    # set from them every frame (FOOT_GUARD)
    dg = bpy.context.evaluated_depsgraph_get()
    for s, sd, _ in SD:
        R[sd]["foot_pts"], R[sd]["toe_pts"] = [], []
    for o in (boot, w.BODY_OB):
        gi = {g.index: g.name for g in o.vertex_groups}
        ev = o.evaluated_get(dg)
        me = ev.to_mesh()
        co = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", co)
        ev.to_mesh_clear()
        co = co.reshape(-1, 3)
        for v in o.data.vertices:
            for g in v.groups:
                if g.weight < 0.95:
                    continue
                n = gi[g.group]
                for s, sd, _ in SD:
                    if n == sd + "Foot":
                        R[sd]["foot_pts"].append(co[v.index])
                    elif n == sd + "Toes":
                        R[sd]["toe_pts"].append(co[v.index])
    for s, sd, _ in SD:
        R[sd]["foot_pts"], R[sd]["toe_pts"] = np.array(R[sd]["foot_pts"]), np.array(R[sd]["toe_pts"])
        print("%s foot: %d rigid foot points, %d toe points" % (sd, len(R[sd]["foot_pts"]), len(R[sd]["toe_pts"])))


def stand():
    """Descriptor of the standing reference."""
    d = dict(hip=R["hips_head"], pr=(0, 0, 0), sp=(0, 0, 0), ch=(0, 0, 0), uc=(0, 0, 0), nk=(0, 0, 0), hd=(0, 0, 0))
    for s, sd, sgn in SD:
        c = R[sd]
        d.update({"sh_" + s: (0, 0, 0), "hp_" + s: c["palm"], "ho_" + s: deg_eul(c["hand_now"] @ c["hand_rest"].inverted()),
                  "ep_" + s: c["elbow"], "cu_" + s: 1.0, "hs_" + s: 1.0, "hk_" + s: 0.0,
                  "ko_" + s: KNEE_HAND, "kr_" + s: hand_eul(sd, (0.15 * sgn, -0.3, -1.0), (0, 1, 0.2)), "fo_" + s: (0, 0, 0), "fr_" + s: (0, 0, 0), "tf_" + s: 0.0,
                  "kp_" + s: (0.0, -1.0, 0.0), "kw_" + s: 0.0, "kn_" + s: (0, 0, 0), "pl_" + s: 1.0,
                  "pk_" + s: 1.0})
    return d


def hand_eul(sd, fingers_dir, palm_dir):
    """Euler (deg) of the hand turned so its fingers point along fingers_dir and its palm faces palm_dir."""
    c = R[sd]
    f0 = c["fdir"]                                      # fingers at rest (T-pose)
    n0 = Vector((0, 0, -1))                             # palm normal at rest (T-pose, palms down)
    f1 = Vector(fingers_dir).normalized()
    n1 = Vector(palm_dir)
    n1 = (n1 - f1 * n1.dot(f1)).normalized()
    A = Matrix((f0, n0, f0.cross(n0))).transposed()
    B = Matrix((f1, n1, f1.cross(n1))).transposed()
    return deg_eul(B @ A.inverted())


# ------------------------------------------------------------------ meshes: parts and measures

class Mesh:
    """Kit pieces with a dominant bone per vertex, for floor and contact measures."""

    def __init__(self, objs, skirt):
        self.objs = objs
        self.skirt = skirt
        self.dom = {}
        for o in objs + ([skirt] if skirt else []):
            gi = {g.index: g.name for g in o.vertex_groups}
            dom, dw = [], []
            for v in o.data.vertices:
                g = max(v.groups, key=lambda x: x.weight, default=None)
                dom.append(gi[g.group] if g else "")
                dw.append(g.weight if g else 0.0)
            self.dom[o.name] = np.array(dom)
            self.dw = getattr(self, "dw", {})
            self.dw[o.name] = np.array(dw)

    def co(self, o):
        ev = o.evaluated_get(bpy.context.evaluated_depsgraph_get())
        me = ev.to_mesh()
        a = np.empty(len(me.vertices) * 3)
        me.vertices.foreach_get("co", a)
        ev.to_mesh_clear()
        M = np.array(o.matrix_world)
        return a.reshape(-1, 3) @ M[:3, :3].T + M[:3, 3]

    def part(self, name):
        """{object: vertex indices} of a contact part."""
        side = {"L": "Left", "R": "Right"}.get(name[-1], "")
        kind = name.split("_")[0]
        out = {}
        for o in self.objs:
            dom = self.dom[o.name]
            if kind == "seat":
                m = np.isin(dom, ["Hips", "Spine"])
            elif kind == "thigh":
                m = np.isin(dom, [side + "UpperLeg"])
            elif kind == "foot":      # the sole: boot points on the foot (the boot's back follows the shin)
                if not o.name.startswith(w.BOOT):
                    continue
                rz = np.array([v.co.z for v in o.data.vertices])
                m = np.isin(dom, [side + b for b in ("Foot", "Toes")]) & (self.dw[o.name] >= 0.9) & (rz < 0.03)
            elif kind == "hand":
                m = np.array([x.startswith(side) and (x.endswith("Hand") or any(f in x for f in RELAX)) for x in dom])
            elif kind == "knee":
                if not o.name.startswith(w.KNEES):
                    continue
                m = np.array([x.startswith(side) for x in dom])
            elif kind == "forearm":
                m = np.isin(dom, [side + "LowerArm"]) & (o.name.startswith(("gotica_brazales", "brazales")) or o == self.objs[0])
            else:
                raise KeyError(name)
            idx = np.nonzero(m)[0]
            if len(idx):
                out[o] = idx
        return out

    def leg_part(self, sd):
        if sd not in getattr(self, "_legs", {}):
            self._legs = getattr(self, "_legs", {})
            self._legs[sd] = {}
            for o in self.objs:
                idx = np.nonzero(np.isin(self.dom[o.name], [sd + b for b in ("LowerLeg", "Foot", "Toes")]))[0]
                if len(idx):
                    self._legs[sd][o] = idx
        return self._legs[sd]

    def lowest(self, part):
        z, where = 1e9, None
        for o, idx in part.items():
            c = self.co(o)[idx]
            i = int(np.argmin(c[:, 2]))
            if c[i, 2] < z:
                z, where = c[i, 2], (o.name, int(idx[i]))
        return z, where


def lap_height(rig, mesh, sd_thigh, xy):
    """Top of the thigh (skin and armour, not the skirt) under a point: ray straight down."""
    from mathutils.bvhtree import BVHTree
    best = -1.0
    for o in mesh.objs:
        c = mesh.co(o)
        dom = mesh.dom[o.name]
        legs = [p.vertices[:] for p in o.data.polygons if "UpperLeg" in dom[p.vertices[0]] or "LowerLeg" in dom[p.vertices[0]]]
        if not legs:          # only the legs: from above the ray met the arm first and the lap hand floated
            continue
        tree = BVHTree.FromPolygons([Vector(p) for p in c], legs)
        hit = tree.ray_cast(Vector((xy[0], xy[1], 2.0)), Vector((0, 0, -1)), 3.0)
        if hit[0] is not None:
            best = max(best, hit[0].z)
    return best


def forearm_over_knee(rig, mesh, s):
    """Signed gap (m) between the forearm (skin, vambrace) and the knee cop of the same side, along z: + = the
    forearm is above. Taken where they overlap in plan (within 3 cm), lowest forearm point over highest cop."""
    sd = dict((a, b) for a, b, _ in SD)[s]
    fa = mesh.part("forearm_" + s)
    kn = mesh.part("knee_" + s)
    F = np.concatenate([mesh.co(o)[i] for o, i in fa.items()])
    K = np.concatenate([mesh.co(o)[i] for o, i in kn.items()])
    kd = KDTree(len(K))
    for i, p in enumerate(K):
        kd.insert(Vector((p[0], p[1], 0.0)), i)
    kd.balance()
    top = K[int(np.argmax(K[:, 2]))]
    gap = 1e9
    for p in F:
        if (p[0] - top[0]) ** 2 + (p[1] - top[1]) ** 2 > 0.06 ** 2:
            continue
        near = kd.find_range(Vector((p[0], p[1], 0.0)), 0.01)
        if near:
            gap = min(gap, p[2] - max(K[i, 2] for _, i, _ in near))
    return gap


# ------------------------------------------------------------------ keys: male

def keys_male(S_only=False):
    """Male: right knee up with the forearm over it, left leg out, left hand flat on the floor beside the hip.
    VRoid arms are short (shoulder to wrist 0.49 m, shoulder ~0.55 m over the floor seated): a hand behind the
    hips (first try, 0.22 m back) was 0.6 m off and the arm missed by 59 cm; beside the hip, under the
    shoulder and a little out and back, it reaches with the elbow almost straight (CAL from the shoulder)."""
    st = stand()
    L, Rr = R["Left"], R["Right"]
    C = CAL
    S = dict(st)
    S.update(
        hip=V(0.03, SEAT_Y, C["hip_z"]), pr=(-14, 0, 6),
        sp=(7, 3, -2), ch=(5, 3, -2), uc=(2, 0, 0), nk=(4, -2, 0), hd=(6, -4, -6),
        sh_L=(0, 4, 0), sh_R=(0, 0, 0),
        fo_R=(0, 0.0, 0.0), fr_R=(-20, 0, 0), tf_R=0.0, kp_R=(-0.35, -0.6, 1.0),
        fo_L=(0.11, C["leg_y"], 0.0), fr_L=(-62, 30, 15), tf_L=8.0, kp_L=(0.7, -0.4, 1.0),
        hp_L=C["palm_L"], ho_L=C["ho_L"], ep_L=(0.3, 1.0, 0.1), cu_L=0.05, hs_L=0.0,
        hp_R=C["palm_R"], ho_R=C["ho_R"], ep_R=(-0.7, 0.3, -0.6), cu_R=1.1, hs_R=0.0, hk_R=1.0,
    )
    # the right hand rests on the raised knee (v2): the forearm laid over it put the elbow over the shoulder
    # (the knee top is one upper arm from it) and the hand turned palm up; the hand stays there from the squat on
    if S_only:
        return S
    z0 = R["hips_head"].z
    down = [
        (1, st),
        (10, dict(hip=V(-0.03, 0.04, z0 - 0.018), pr=(2, -2, 0), hd=(10, 0, 0), nk=(4, 0, 0))),
        (17, dict(fo_L=(0.05, -0.08, 0.06), fr_L=(-6, 0, 0), hip=V(-0.03, 0.08, z0 - 0.07), sp=(6, 0, 0),
                  kp_L=(0.15, -1.0, 0.1), pl_L=0.0)),
        (24, dict(fo_L=(0.07, -0.16, 0.0), fr_L=(-10, 0, 0), pl_L=1.0, hip=V(-0.02, 0.14, 0.86), pr=(9, 0, 2),
                  sp=(10, 0, 2), ch=(6, 0, 2), hd=(12, 0, 2), hp_L=L["palm"] + V(0.06, 0.06, -0.10),
                  hp_R=Rr["palm"] + V(-0.04, -0.15, 0.06), ep_R=(0, 1, -0.3), kp_L=(0.2, -1.0, 0.3))),
        (38, dict(hip=V(0.0, 0.33, 0.56), pr=(14, 0, 6), sp=(13, 2, 4), ch=(9, 2, 6), uc=(4, 0, 0), hd=(6, 0, 8),
                  fr_R=(14, 0, 0), tf_R=-14.0, fr_L=(0, 0, 0), kp_L=(0.3, -0.9, 0.6),
                  hp_L=C["palm_L"] + V(0.0, -0.06, 0.30), ho_L=S["ho_L"], cu_L=0.4, hs_L=0.0,
                  hk_R=1.0, cu_R=0.7, ep_R=(-0.5, 0.3, 0.4), kp_R=(-0.3, -0.9, 0.5))),
        (46, dict(cu_R=0.9, ep_R=(-0.6, 0.3, -0.1))),
        # the floor hand lands first (51) and the hips keep going down onto it, slowing to the floor: v1 hung the
        # hips at the squat for 8 frames and then dropped them with the hand ("that would hurt")
        # (arms are short: the trunk leans over the hand so the shoulder comes down to it)
        (48, dict(hip=V(0.02, 0.50, 0.31), pr=(4, 4, 6), sp=(10, 8, 0), ch=(6, 7, 0),
                  fr_R=(6, 0, 0), tf_R=-6.0, hp_L=C["palm_L"] + V(0, -0.01, 0.04), cu_L=0.1)),
        (53, dict(hp_L=C["palm_L"], cu_L=0.05)),
        (55, dict(hip=S["hip"] + V(0, -0.01, 0.045), pr=(-6, 3, 6), sp=(4, 6, -2), ch=(2, 5, -2),
                  fr_R=(0, 0, 0), tf_R=0.0)),
        (60, dict(hip=S["hip"], pr=S["pr"], sp=(0, 3, -2), ch=(-1, 3, -2), uc=(0, 0, 0), hp_L=C["palm_L"],
                  hd=(2, -3, -3), kp_R=S["kp_R"], kp_L=(0.4, -0.8, 0.8))),
        (64, dict(pl_L=1.0, fr_R=S["fr_R"])),
        (70, dict(fo_L=(0.10, (C["leg_y"] - 0.16) / 2, 0.035), fr_L=(-36, 14, 8), pl_L=0.0, kp_L=(0.6, -0.5, 1.0),
                  sp=(6, 3, -2), ch=(4, 3, -2), uc=(2, 0, 0), hd=(8, -4, -6))),
        (77, dict(fo_L=S["fo_L"], fr_L=S["fr_L"], tf_L=S["tf_L"], kp_L=S["kp_L"], pl_L=1.0, sp=(9, 3, -2),
                  ch=(6, 3, -2), uc=(3, 0, 0))),
        (88, S),
    ]
    up = [
        (1, S),
        (10, dict(sp=(2, 3, -2), ch=(1, 3, -2), hd=(0, -2, -2), cu_R=0.8)),
        (17, dict(fo_L=(0.06, -0.12, 0.05), fr_L=(-30, 12, 8), kp_L=(0.1, -0.9, 0.6), tf_L=0.0, pl_L=0.0,
                  fr_R=(-4, 0, 0))),
        (26, dict(fo_L=(0.05, 0.0, 0.0), fr_L=(0, 0, 0), pl_L=1.0, kp_L=(0.0, -1.0, 0.6), sp=(14, 3, 2), ch=(9, 3, 4),
                  uc=(4, 0, 0), pr=(2, 0, 6), hd=(-4, 0, 0), fr_R=(0, 0, 0), hp_L=C["palm_L"], hs_L=0.0,
                  ep_R=(-0.9, 0.3, 0.1))),
        (30, dict(hip=S["hip"] + V(0, -0.02, 0.015), pr=(8, 0, 5), kp_R=(-0.3, -0.9, 0.6), cu_L=0.3,
                  hp_L=C["palm_L"] + V(0.0, -0.005, 0.04))),
        # v2: the left hand pushes off the floor and hangs free; only the right one rides its knee (taking the
        # left hand to the high left knee sent the elbow over the shoulder, 0.85 m, and jumped it 30 cm in a frame)
        (33, dict(hp_L=C["palm_L"] + V(0.07, -0.03, 0.20), cu_L=0.6, ep_L=(0.7, 0.4, -0.6), ep_R=(-0.9, 0.2, 0.3))),
        (40, dict(hs_L=1.0, hp_L=V(0.30, 0.40, 0.42), ho_L=L["ho"], cu_L=0.9, ep_L=(0.6, 0.4, -0.6))),
        (42, dict(hip=V(0.01, 0.44, 0.50), pr=(20, 0, 2), sp=(16, 0, 2), ch=(11, 0, 2), hd=(-8, 0, 0))),
        (48, dict(ko_R=V(*KNEE_HAND) + V(-0.04, -0.04, 0.07), cu_R=0.9)),
        (53, dict(hip=V(0.0, 0.24, 0.70), pr=(15, 0, 1), sp=(11, 0, 1), ch=(8, 0, 1), hk_L=0.0, hk_R=0.0, hs_L=1.0,
                  hs_R=1.0, hp_L=V(0.33, 0.10, 0.82), hp_R=V(-0.33, 0.10, 0.82), ep_L=(0.5, 0.4, -0.5),
                  ep_R=(-0.5, 0.4, -0.5))),
        (59, dict(hip=V(0.0, 0.14, 0.84), pr=(10, 0, 0), sp=(7, 0, 0), ch=(4, 0, 0), uc=(2, 0, 0), hd=(-4, 0, 0),
                  hk_L=0.0, hk_R=0.0, hs_L=1.0, hs_R=1.0, hp_L=L["palm"] + V(0.05, -0.02, -0.06),
                  hp_R=Rr["palm"] + V(-0.05, -0.02, -0.06), ho_L=L["ho"], ho_R=Rr["ho"], cu_L=1.0, cu_R=1.0,
                  ep_L=L["elbow"], ep_R=Rr["elbow"])),
        (64, dict(hip=R["hips_head"] + V(0, 0.02, -0.02), pr=(3, 0, 0), sp=(2, 0, 0), ch=(1, 0, 0), uc=(0, 0, 0),
                  hd=(2, 0, 0), kp_L=(0, -1, 0), kp_R=(0, -1, 0))),
        (68, dict(fo_L=(0.025, 0.0, 0.012), pl_L=0.0)),
        (72, dict(st, pl_L=1.0)),
    ]
    return S, down, up


CAL = {}
SEAT_Y = 0.62               # hips behind the planted right foot (v1 0.62: knee at 113 deg, its top nearly at shoulder
# height, so the forearm resting on it pushed the elbow over the shoulder; the gothic cop also gapes past ~115)
KNEE_HAND = (0.0, -0.10, 0.045)   # palm centre from the knee joint, knee frame at rest: on the top front of the
# bent knee (on the front, -0.03 low, the forearm came over the thigh and through the cop's side: 30 mm)
LEG_OUT = 18.0              # knee bend of the leg lying out (relaxed, not locked)
HAND_REACH = 0.965          # shoulder-to-wrist distance of the floor hand, share of the arm (elbow ~30 deg)
HAND_DIR = (0.80, 0.60, 0.0)  # floor hand from under the left shoulder: out and a little back (and its fingers)


def calibrate_male(rig, mesh):
    """Seat, both feet and the floor hand on the floor; right forearm resting on the right knee cop. The floor
    hand goes out and back from under the left shoulder as far as the arm reaches at HAND_REACH."""
    CAL.update(hip_z=0.16, foot_R=0.0, foot_L=0.0, hand_z=0.03, leg_y=-0.40, leg_out=LEG_OUT, palm_L=V(0.25, 0.62, 0.03),
               palm_R=V(-0.13, 0.30, 0.50), ho_L=hand_eul("Left", HAND_DIR, (0, 0, -1)), fk_lift=0.05,
               ho_R=hand_eul("Right", (-0.15, -0.45, -0.88), (0.35, 0.9, -0.1)), ep_R=(0.1, 0.5, -1.0))
    body = mesh.objs[0]
    for it in range(12):
        S = keys_male(S_only=True)
        pose(rig, Track([(1, S)]).at(1))
        P = rig.pose.bones
        knee = P["RightLowerLeg"].head.copy()
        sh = P["LeftUpperArm"].head.copy()
        seat = mesh.lowest(mesh.part("seat"))
        fr_, fl_ = mesh.lowest(mesh.part("foot_R")), mesh.lowest(mesh.part("foot_L"))
        hl = mesh.lowest({o: i[np.isin(mesh.dom[o.name][i], ["LeftHand", "LeftThumbProximal"])]
                          for o, i in mesh.part("hand_L").items()})
        gap = forearm_over_knee(rig, mesh, "R")
        CAL["fk_lift"] += KNEE_REST_GAP - gap if gap < 1e8 else 0.0
        wr = P["LeftHand"].head
        print("calibrate %d: seat %.1f mm (%s), foot R %.1f L %.1f, hand L %.1f, forearm over knee %.1f mm; "
              "knee %s; left shoulder %s, wrist %.3f m from it (arm %.3f)" % (
                  it, seat[0] * 1000, seat[1], fr_[0] * 1000, fl_[0] * 1000, hl[0] * 1000, gap * 1000,
                  tuple(round(x, 3) for x in knee), tuple(round(x, 3) for x in sh), (wr - sh).length,
                  R["Left"]["arm_len"]))
        CAL["hip_z"] += FLOOR_GAP["seat"] - seat[0]
        bend = math.degrees((P["LeftLowerLeg"].head - P["LeftUpperLeg"].head).angle(
            P["LeftFoot"].head - P["LeftLowerLeg"].head))
        th = mesh.lowest(mesh.part("thigh_L"))[0]
        # the thigh lying out must not go under the floor: bend the knee a little more if it does
        CAL["leg_out"] = max(LEG_OUT, CAL["leg_out"] + (FLOOR_GAP["seat"] - th) / 0.004 * 1.0)
        CAL["leg_y"] += (CAL["leg_out"] - bend) * 0.0018    # heel per degree (near straight the knee answers fast)
        print("  left leg out: knee %.1f deg (want %.1f), heel offset y %.3f, thigh lowest %.1f mm" % (
            bend, CAL["leg_out"], CAL["leg_y"], th * 1000))

        CAL["hand_z"] += FLOOR_GAP["hand"] - hl[0]
        reach = HAND_REACH * R["Left"]["arm_len"]
        flat = math.sqrt(max(0.0, reach ** 2 - (sh.z - CAL["hand_z"]) ** 2))
        dirn = Vector(HAND_DIR).normalized()
        wrist = Vector((sh.x, sh.y, CAL["hand_z"])) + dirn * flat
        CAL["palm_L"] = wrist + eul(S["ho_L"]) @ R["Left"]["palm_off"]
        level_hand(mesh, body, "Left", "ho_L")
        forearm_on_knee(rig, mesh, S, "Right")
        depth, _ = hand_depth("Right")          # the right hand resting on its knee: lifted out of the cop
        CAL["knee_lift_R"] = CAL.get("knee_lift_R", KNEE_LIFT) + depth * 0.9
        print("  right hand on the knee: %.1f mm inside, lift %.1f mm" % (depth * 1000, CAL["knee_lift_R"] * 1000))


FOREARM = dict(dir=(-0.35, -0.85, -0.40), wrist_flex=35.0)   # elbow end on the knee top, forearm hanging out, forward and down;
# contact point at this share from the elbow; the hand hangs past the knee. v1 (dir z -0.30, at 0.55) put the
# elbow inside the knee and 6 cm over the shoulder, the forearm across the knee from inside: a twisted arm. The
# knee top is one upper arm (0.237 m) from the shoulder, so the elbow end is what rests on it


def forearm_on_knee(rig, mesh, S, sd):
    """Rest the elbow end of the forearm on the top of the knee cop (CAL['fk_lift'] over its highest point), the
    forearm and hand hanging forward from it. The first try aimed the wrist at a point by the knee and measured
    the gap over the plan overlap: the elbow sank into the cop and the forearm stood up to the helmet."""
    P = rig.pose.bones
    kn = mesh.part("knee_" + sd[0])
    K = np.concatenate([mesh.co(o)[i] for o, i in kn.items()])
    top = Vector(K[int(np.argmax(K[:, 2]))])
    sh = P[sd + "UpperArm"].head.copy()
    rest = {n: rig.data.bones[sd + n].head_local for n in ("UpperArm", "LowerArm", "Hand")}
    Lu, Lf = (rest["LowerArm"] - rest["UpperArm"]).length, (rest["Hand"] - rest["LowerArm"]).length
    C = top + Vector((0, 0, CAL["fk_lift"]))
    d0 = Vector(FOREARM["dir"]).normalized()

    # the elbow end rests on the cop: elbow an upper arm from the shoulder toward the contact, forearm hanging
    # out, forward and down from it (the knee top is about one upper arm from the shoulder)
    d = d0
    lo_, hi_ = 0.0, 0.8              # contact share along the forearm so the elbow is an upper arm from the shoulder
    for _ in range(30):
        m = (lo_ + hi_) / 2
        lo_, hi_ = (m, hi_) if (C - d * m * Lf - sh).length < Lu else (lo_, m)
    at = (lo_ + hi_) / 2
    E = C - d * at * Lf
    E = sh + (E - sh).normalized() * Lu
    a = at
    W = E + d * Lf
    lat = d.cross(Vector((0, 0, 1))).normalized()
    fing = Matrix.Rotation(math.radians(FOREARM["wrist_flex"]), 3, lat) @ d
    if fing.z > d.z:
        fing = Matrix.Rotation(-math.radians(FOREARM["wrist_flex"]), 3, lat) @ d
    palm = (fing.cross(lat)).normalized()
    if palm.z > 0:
        palm = -palm
    # the hanging hand is turned from the forearm as posed (half pronated, wrist bent): turned in the world, the
    # forearm had to twist 176 deg to give it (v1's "twisted arm")
    P = rig.pose.bones
    CAL["ho_R"] = deg_eul(hand_from_forearm(sd, dev(P[sd + "UpperArm"]), dev(P[sd + "LowerArm"]),
                                            HANG["sup"], HANG["flex"], HANG["uln"]))
    CAL["palm_R"] = W + eul(CAL["ho_R"]) @ R[sd]["palm_off"]
    CAL["ep_R"] = tuple((E - (sh + W) / 2).normalized())
    print("  forearm on knee: cop top %s, elbow %.3f m from the shoulder (upper arm %.3f), contact at %.2f of the forearm, lift %.1f mm" % (
        tuple(round(x, 3) for x in top), (E - sh).length, Lu, a, CAL["fk_lift"] * 1000))


def level_hand(mesh, body, sd, key):
    """Turn the floor hand so the palm heel and the index and little fingertips lie in a level plane (the
    first flat hand had the thumb side down: palm 11.6 mm and little finger 7.7 mm over the floor)."""
    c = mesh.co(body)
    dom = mesh.dom[body.name]

    def low(name):
        pts = c[np.nonzero(dom == name)[0]]
        return Vector(pts[int(np.argmin(pts[:, 2]))])
    P = BODY_RIG[0].pose.bones
    a, b, e = P[sd + "Hand"].head, P[sd + "IndexProximal"].head, P[sd + "LittleProximal"].head
    palm = c[np.nonzero(np.isin(dom, [sd + "Hand", sd + "ThumbProximal"]))[0]]
    floor = palm[:, 2].min()
    for fg in ("Thumb", "Index", "Middle", "Ring", "Little"):       # each fingertip pad on the floor
        tip = low(sd + fg + "Distal")
        dz = tip.z - (floor + (0.004 if fg == "Thumb" else 0.0015))
        FINGER_FIX[sd][fg] = FINGER_FIX[sd].get(fg, 0.0) + math.degrees(math.atan(dz / 0.07)) * 0.8
    n = (b - a).cross(e - a).normalized()
    if n.z < 0:
        n = -n
    print("  %s hand: palm %.1f mm; knuckle plane tilt %.1f deg; finger fix %s" % (
        sd, floor * 1000, math.degrees(n.angle(Vector((0, 0, 1)))),
        {k: round(v, 1) for k, v in FINGER_FIX[sd].items()}))
    CAL[key] = deg_eul(n.rotation_difference(Vector((0, 0, 1))).to_matrix() @ eul(CAL[key]))


# ------------------------------------------------------------------ keys: female

FEM = dict(
    hip=(-0.10, 0.67), pr=(-6.0, -24.0, 24.0),      # seated on the right hip, pelvis turned toward the knees
    # (y 0.45 put the knees beside the standing left foot: the front leg of the half kneel folded to 148 deg)
    thigh=dict(Right=20.0, Left=38.0),              # thighs forward and to her left (deg from straight ahead)
    shin=dict(Right=52.0, Left=46.0),               # shins back and to her left (deg from straight back)
    foot_plantar=25.0,                              # feet pointed along the shin, a little more than the heel pose
    kneel_kz=0.06,                                  # knee joint over the floor kneeling (cop front on the floor)
    kneel_shin=dict(Right=12.0, Left=-6.0),         # kneeling the shins lie back side by side (the seated ones cross)
)


def kneel_ankle(K, sd, az):
    Sh = R[sd]["leg_len"] - R[sd]["thigh"]
    b = math.radians(FEM["kneel_shin"][sd])
    fs = math.sqrt(max(0.0, Sh * Sh - (az - K.z) ** 2))
    return Vector((K.x + fs * math.sin(b), K.y + fs * math.cos(b), az))


def leg_from_hip(H, sd, kz, az):
    """Knee and ankle from a hip joint: thigh and shin lying on the floor in their FEM directions (lengths
    exact, so a pinned knee is always a thigh from its hip and a shin from its ankle)."""
    T = R[sd]["thigh"]
    Sh = R[sd]["leg_len"] - T
    a = math.radians(FEM["thigh"][sd])
    ft = math.sqrt(max(0.0, T * T - (kz - H.z) ** 2))
    K = Vector((H.x + ft * math.sin(a), H.y - ft * math.cos(a), kz))
    b = math.radians(FEM["shin"][sd])
    fs = math.sqrt(max(0.0, Sh * Sh - (az - kz) ** 2))
    A = Vector((K.x + fs * math.sin(b), K.y + fs * math.cos(b), az))
    return K, A


def keys_female(S_only=False):
    """Female: yokozuwari, legs folded to her left (+X), on the right hip, right hand flat on the floor, left hand
    on the lap. Down: curtsy step back with the right foot onto its toes, right knee down, left knee down beside it
    (tall kneel, shins on their fronts), then the hips go down to her right: the knees and feet stay where they
    are and each leg rolls about its own knee-ankle line onto its side."""
    st = stand()
    L, Rr = R["Left"], R["Right"]
    C = CAL
    KR, KL, AR, AL = C["K_Right"], C["K_Left"], C["A_Right"], C["A_Left"]
    S = dict(st)
    S.update(
        hip=V(FEM["hip"][0], FEM["hip"][1], C["hip_z"]), pr=FEM["pr"],
        sp=(4, -4, -10), ch=(3, -3, -7), uc=(1, 0, -2), nk=(2, 3, 2), hd=(4, 7, 4),
        sh_L=(0, 0, 0), sh_R=(0, 4, 0),
        fo_R=tuple(AR - Rr["ankle"]), fr_R=C["fr_Right"], tf_R=8.0, kw_R=1.0, kn_R=KR, pl_R=1.0,
        fo_L=tuple(AL - L["ankle"]), fr_L=C["fr_Left"], tf_L=8.0, kw_L=1.0, kn_L=KL, pl_L=1.0,
        pk_L=1.0 if FEM.get("kz_left", 0.08) <= 0.08 else 0.0, pk_R=1.0,
        kp_R=(0, -1, 0), kp_L=(0, -1, 0),
        hp_R=C["palm_R"], ho_R=C["ho_R"], ep_R=(-0.4, 1.0, 0.1), cu_R=0.05, hs_R=0.0,
        hp_L=C["lap_L"], ho_L=C["lap_ho"], ep_L=(0.6, 0.4, -0.3), cu_L=0.55, hs_L=0.0,
    )
    if FEM_POSE[0] == "seiza":
        S = seiza_pose(st)
    if S_only:
        return S
    z0 = R["hips_head"].z
    kz = FEM["kneel_kz"]
    KRk, KLk = V(KR.x, KR.y, kz), V(KL.x, KL.y, kz)
    ARk, ALk = kneel_ankle(KRk, "Right", C["kneel_az"]), kneel_ankle(KLk, "Left", C["kneel_az"])
    top_R, top_L = C["kneel_fr_Right"], C["kneel_fr_Left"]       # feet on their tops, along the shin
    kneel = V((KR.x + KL.x) / 2, (KR.y + KL.y) / 2 + 0.02, kz + R["Right"]["thigh"] + 0.035)
    land_R = ARk + V(-0.02, -0.12, 0.10)         # the right foot lands on its toes, then rolls onto its top
    down = [
        (1, st),
        (12, dict(hip=V(0.03, 0.03, z0 - 0.02), pr=(0, 3, 0), hd=(12, 0, -8), nk=(4, 0, -4), sp=(2, 2, 0))),
        (22, dict(fo_R=(-0.02, 0.24, 0.08), fr_R=(25, 0, -10), pl_R=0.0,
                  hip=V(0.03, 0.08, z0 - 0.08), kp_R=(0, -1, 0.2))),
        (32, dict(fo_R=tuple(land_R - Rr["ankle"]), fr_R=(55, 0, -FEM["shin"]["Right"] / 2), tf_R=-35.0, pl_R=1.0,
                  hip=V(0.02, (0.08 + kneel.y) / 2, 0.78), pr=(4, 2, 4), sp=(3, 0, 0), hd=(14, 0, -6))),
        (40, dict(hk_L=0.7, ko_L=V(*KNEE_HAND) + V(0, -0.03, 0.12), cu_L=0.8, ep_L=(0.6, 0.3, 0.3))),
        (46, dict(fo_R=tuple(ARk - Rr["ankle"]), fr_R=top_R, tf_R=10.0, kw_R=1.0, kn_R=KRk, kp_R=(0, -1, -0.3),
                  ko_L=KNEE_HAND,
                  hip=kneel + V(0.03, -0.02, 0.0), pr=(3, 0, 6), sp=(6, 0, 0), ch=(3, 0, 0), kp_L=(0.1, -1, 0.3),
                  hk_L=1.0, cu_L=0.8, ep_L=(0.6, 0.3, 0.3), hp_R=V(-0.24, kneel.y - 0.08, 0.52))),
        (48, dict(ko_L=V(*KNEE_HAND) + V(0.03, -0.04, 0.12), cu_L=0.9)),
        (51, dict(fo_L=(0.0, 0.02, 0.03), fr_L=(20, 0, 0), pl_L=0.0, hk_L=0.0, hp_L=V(0.26, kneel.y - 0.14, 0.60),
                  hs_L=1.0, ho_L=L["ho"], ep_L=(0.6, 0.4, -0.3), cu_L=1.0)),
        (58, dict(fo_L=tuple((ALk - L["ankle"]) * 0.5 + V(0.20, 0.0, 0.03)), fr_L=(70, 0, -30), pl_L=0.0,
                  kp_L=(1.0, -0.3, -0.6), hip=kneel + V(-0.02, 0.0, -0.01), pr=(2, -4, 10))),
        (64, dict(kw_L=0.0, kn_L=KLk)),
        (63, dict(hp_L=V(0.18, kneel.y - 0.18, 0.58))),
        (70, dict(fo_L=tuple(ALk - L["ankle"]), fr_L=top_L, tf_L=10.0, pl_L=1.0, kw_L=1.0, kp_L=(0, -1, -0.3),
                  hip=kneel, pr=(0, -2, 14), sp=(1, -1, -4), ch=(1, -1, -3), hd=(10, 2, -6))),
        (76, dict(pk_L=S["pk_L"], pl_L=0.0, kn_L=KL + V(0, 0, 0.05), fo_L=tuple(AL + V(0, 0, 0.08) - L["ankle"]),
                  fr_L=S["fr_L"], tf_L=8.0, hip=kneel + V(-0.03, 0.03, -0.03))),
        (80, dict(hip=(kneel + S["hip"]) / 2 + V(0, 0, 0.07), pr=(-3, -6, 20), sp=(5, -4, -7), ch=(3, -3, -5),
                  pl_R=0.3, fo_R=tuple((ARk + AR) / 2 - Rr["ankle"]),
                  hp_R=C["palm_R"] + V(0.03, -0.03, 0.10), ho_R=S["ho_R"], hs_R=0.0, cu_R=0.3,
                  hp_L=C["lap_L"] + V(0.05, -0.02, 0.20), ho_L=S["ho_L"], hs_L=0.0)),
        (86, dict(fo_R=S["fo_R"], fr_R=S["fr_R"], pl_R=1.0)),
        (88, dict(hip=S["hip"] + V(0, 0, 0.025), pr=S["pr"], hp_R=C["palm_R"] + V(0, 0, 0.025), cu_R=0.1, kn_R=KR,
                  kn_L=KL + V(0, 0, 0.02),
                  fo_R=S["fo_R"], fo_L=S["fo_L"], fr_R=S["fr_R"], fr_L=S["fr_L"], tf_R=8.0, tf_L=8.0)),
        (94, dict(hip=S["hip"], sp=(6, -5, -10), ch=(4, -4, -7), hd=(6, 6, 4), hp_L=C["lap_L"] + V(0, 0, 0.015),
                  hp_R=C["palm_R"], cu_R=0.05,
                  kn_L=KL, pl_L=1.0)),
        (106, S),
    ]
    up = [
        (1, S),
        (5, dict(hp_L=C["lap_L"] + V(0.03, 0.0, 0.10), cu_L=0.7)),
        (10, dict(sp=(7, -6, -8), ch=(5, -5, -5), hd=(2, 3, 2), hp_L=KL + V(0.0, -0.02, 0.14), cu_L=0.7,
                  ho_L=hand_eul("Left", (0.2, -0.6, -0.8), (0, 0.3, -1)), ep_L=(0.6, 0.5, 0.2))),
        # the descent backwards (it never crossed the legs): hips up, left leg up over, the right shin out from
        # under it, left knee down to the kneel (sweeping the right shin first with the hips down folded the right
        # knee to 161 deg and drove it 30 mm through the left leg)
        (14, dict(hip=S["hip"] + V(0, 0, 0.05), hp_L=C["lap_L"] + V(0.06, 0.0, 0.16), cu_L=0.8)),
        (18, dict(pl_L=0.0, kn_L=KL + V(0, 0, 0.05), fo_L=tuple(AL + V(0, 0, 0.08) - L["ankle"]),
                  hip=S["hip"] + V(0, 0, 0.06))),
        (22, dict(hip=(kneel + S["hip"]) / 2 + V(0, 0, 0.07), pr=(-3, -6, 20), sp=(5, -4, -7), ch=(3, -3, -5),
                  pl_R=0.3, fo_R=tuple((ARk + AR) / 2 - Rr["ankle"]), hp_L=V(0.30, KL.y - 0.05, 0.55), hs_L=1.0,
                  ho_L=L["ho"], ep_L=L["elbow"], cu_L=1.0)),
        (24, dict(hp_R=C["palm_R"] + V(0.02, -0.02, 0.06), cu_R=0.4)),
        (26, dict(fo_R=tuple(ARk - Rr["ankle"]), fr_R=top_R, pl_R=1.0, hip=kneel + V(-0.03, 0.03, -0.03))),
        (30, dict(pk_L=1.0, kn_L=KLk, fo_L=tuple(ALk - L["ankle"]), fr_L=top_L, pl_L=1.0)),
        (32, dict(hip=kneel, pr=(0, -2, 14), sp=(3, -1, -4), ch=(2, -1, -3), hd=(4, 0, -4), kn_R=KRk, kn_L=KLk, pk_L=1.0,
                  pl_R=1.0, pl_L=1.0,
                  fo_R=tuple(ARk - Rr["ankle"]), fo_L=tuple(ALk - L["ankle"]), fr_R=top_R, fr_L=top_L,
                  hp_R=V(-0.24, kneel.y - 0.08, 0.52), hs_R=1.0, ho_R=Rr["ho"], ep_R=Rr["elbow"], cu_R=1.0)),
        (34, dict(kw_L=1.0)),
        # the free left arm balances out to the side, elbow bent (v1 held it straight ahead at chest height)
        (38, dict(kw_L=0.0, hp_L=V(0.36, kneel.y - 0.06, 0.66), ep_L=(0.6, 0.4, -0.5))),
        (48, dict(fo_L=tuple((ALk - L["ankle"]) * 0.5 + V(0.20, -0.02, 0.03)), fr_L=(70, 0, -30), pl_L=0.0,
                  kp_L=(1.0, -0.3, -0.6), hip=kneel + V(0.0, -0.02, -0.01), pr=(3, -2, 6))),
        (58, dict(fo_L=(0, 0, 0), fr_L=(0, 0, 0), tf_L=0.0, pl_L=1.0, kp_L=(0, -1, 0.3), hip=kneel + V(0.02, -0.05, 0.0),
                  pr=(5, 2, 4), sp=(6, 1, 0), hk_L=0.0, cu_L=0.8, ep_L=(0.6, 0.3, 0.3))),
        (61, dict(hk_L=0.6, ko_L=V(*KNEE_HAND) + V(0.03, -0.04, 0.18))),
        (65, dict(hk_L=1.0, ko_L=KNEE_HAND)),
        (64, dict(kw_R=1.0)),
        (72, dict(kw_R=0.0, hip=V(0.02, (0.08 + kneel.y) / 2, 0.74), pr=(8, 2, 2), sp=(6, 2, 0), ch=(3, 0, 0),
                  hd=(2, 0, 0), fo_R=tuple(land_R - Rr["ankle"]), fr_R=(55, 0, -FEM["shin"]["Right"] / 2), tf_R=-35.0,
                  kp_R=(0, -1, 0.2))),
        (76, dict(hk_L=0.0, hp_L=L["palm"] + V(0.03, 0.0, -0.12), hs_L=1.0, ho_L=L["ho"], ep_L=L["elbow"], cu_L=1.0)),
        (80, dict(fo_R=(-0.02, 0.24, 0.08), fr_R=(25, 0, -10), pl_R=0.0,
                  hip=V(0.03, 0.08, z0 - 0.08), pr=(3, 2, 0), sp=(2, 1, 0), ch=(1, 0, 0))),
        (88, dict(fo_R=(0, 0, 0), fr_R=(0, 0, 0), tf_R=0.0, pl_R=1.0, kp_R=(0, -1, 0), kp_L=(0, -1, 0),
                  hip=V(0.02, 0.03, z0 - 0.015), pr=(0, 2, 0), sp=(0, 1, 0), hd=(2, 0, 0))),
        (98, st),
    ]
    if FEM_POSE[0] == "seiza":
        g = dict(land_R=land_R, ARk=ARk, ALk=ALk, KRk=KRk, KLk=KLk, top_R=top_R, top_L=top_L)
        return S, seiza_down(S, st, kneel, g), seiza_up(S, up, kneel)
    return S, down, up


# ------------------------------------------------------------------ female seiza (v2)
# The author (2026-11-23): the yokozuwari "looks like lying down on a bed" -> seiza: kneeling, sitting back on
# the heels. The way down keeps v1's curtsy, half kneel and tall kneel (frames 1-70) with the knees side by
# side in front; from the tall kneel the hips go back and down onto the heels. Standing up: hips up to the tall
# kneel, then v1's way up from there.
FEM_POSE = ["seiza"]                 # "yoko" gives v1 back
SEIZA = dict(knee_x=0.075, knee_y=0.36, shin_in=1.5, seat_gap=0.002, pitch=6.0, lap_at=0.48)


def seiza_pose(st):
    C = CAL
    kz = FEM["kneel_kz"]
    S = dict(st)
    KR, KL = V(C["K_Right"].x, C["K_Right"].y, kz), V(C["K_Left"].x, C["K_Left"].y, kz)
    S.update(
        hip=V(0.0, C["K_Right"].y + 0.30, C["hip_z"]), pr=(SEIZA["pitch"], 0, 0),
        sp=(-2, 0, 0), ch=(-2, 0, 0), uc=(-1, 0, 0), nk=(3, 0, 0), hd=(5, 0, 0),
        sh_L=(0, 0, 0), sh_R=(0, 0, 0),
        fo_R=tuple(kneel_ankle(KR, "Right", C["kneel_az"]) - R["Right"]["ankle"]), fr_R=C["kneel_fr_Right"], tf_R=10.0,
        fo_L=tuple(kneel_ankle(KL, "Left", C["kneel_az"]) - R["Left"]["ankle"]), fr_L=C["kneel_fr_Left"], tf_L=10.0,
        kw_R=1.0, kw_L=1.0, kn_R=KR, kn_L=KL, pl_R=1.0, pl_L=1.0, pk_R=1.0, pk_L=1.0, kp_R=(0, -1, 0), kp_L=(0, -1, 0),
        hp_R=C["lapS_Right"], ho_R=C["lapS_ho_Right"], ep_R=(-0.6, 0.5, -0.2), cu_R=0.6, hs_R=0.0, hk_R=0.0,
        hp_L=C["lapS_Left"], ho_L=C["lapS_ho_Left"], ep_L=(0.6, 0.5, -0.2), cu_L=0.6, hs_L=0.0, hk_L=0.0,
    )
    return S


def seiza_down(S, st, kneel, g):
    """Standing to seiza in overlapping phases (v2b): the hips keep going down the whole way (weight shift,
    right foot back onto its toes, right knee down, left knee down beside it in front) and start back onto the
    heels while the left knee is still landing; the left hand rides the front knee and both hands make one long
    trip to the thighs. The first v2 reused v1's chain of separate phases: the hips stopped 4 times and held at
    kneeling height 24 frames, the left hand went knee -> air -> lap in a few keys (the author: "robotic")."""
    z0 = R["hips_head"].z
    L = R["Left"]
    lapR, lapL = Vector(S["hp_R"]), Vector(S["hp_L"])
    Sh = Vector(S["hip"])
    AL = Vector(S["fo_L"])
    back = lambda k: kneel + (Sh - kneel) * k  # noqa: E731
    return [
        (1, st),
        (12, dict(hip=V(0.03, 0.03, z0 - 0.025), pr=(0, 3, 0), hd=(12, 0, -6), nk=(4, 0, -3), sp=(2, 2, 0))),
        (24, dict(fo_R=(-0.01, 0.20, 0.07), fr_R=(25, 0, 0), pl_R=0.0, hip=V(0.03, 0.10, z0 - 0.10),
                  pr=(3, 3, 0), kp_R=(0, -1, 0.2))),
        (34, dict(fo_R=tuple(g["land_R"] - R["Right"]["ankle"]), fr_R=(55, 0, 0), tf_R=-35.0, pl_R=1.0,
                  hip=V(0.02, (0.10 + kneel.y) / 2, 0.70), pr=(5, 2, 2), sp=(4, 0, 0), hd=(14, 0, -4),
                  hk_L=0.6, ko_L=V(*KNEE_HAND) + V(0, -0.03, 0.12), cu_L=0.8, ep_L=(0.6, 0.3, -0.3),
                  kp_L=(0.0, -1.0, 0.5))),   # front knee forward and up over its foot (unset it fell out to the side)
        (44, dict(fo_R=tuple(g["ARk"] - R["Right"]["ankle"]), fr_R=g["top_R"], tf_R=10.0, kw_R=1.0, kn_R=g["KRk"],
                  kp_R=(0, -1, -0.3), hip=kneel + V(0.03, -0.03, 0.01), pr=(4, 0, 2), sp=(6, 0, 0), ch=(3, 0, 0),
                  hk_L=1.0, ko_L=KNEE_HAND, hp_R=V(-0.27, kneel.y - 0.04, 0.52), ep_R=(-0.5, 0.4, -0.5),
                  cu_R=1.0)),
        (52, dict(fo_L=(0.0, 0.02, 0.03), fr_L=(20, 0, 0), pl_L=0.0, hip=kneel + V(0.02, -0.01, 0.0), kp_L=(0.0, -1.0, 0.3),
                  pr=(5, 0, 0), hd=(12, 0, 0))),
        # the left hand leaves the front knee before the hips go back (held to 56 the arm fell 95 mm short)
        # and heads for the thigh in one trip
        (49, dict(hk_L=0.0, hs_L=1.0, hp_L=V(0.22, 0.04, 0.60), ho_L=S["ho_L"], ep_L=S["ep_L"], cu_L=0.9)),
        (58, dict(fo_L=tuple(AL * 0.5 + V(0.02, -0.02, 0.07)), fr_L=(50, 0, 0), kp_L=(0.1, -1.0, -0.7),
                  kw_L=0.0, kn_L=g["KLk"], hip=kneel + V(0.0, 0.0, -0.005))),
        (66, dict(fo_L=tuple(g["ALk"] - R["Left"]["ankle"]), fr_L=g["top_L"], tf_L=10.0, pl_L=1.0, kw_L=1.0,
                  kp_L=(0, -1, -0.3), hip=back(0.18), pr=(9, 0, 0), sp=(5, 0, 0), ch=(3, 0, 0), hd=(10, 0, 0),
                  hp_R=lapR + V(0, -0.04, 0.24), hp_L=lapL + V(0, -0.04, 0.24), ho_R=S["ho_R"], ho_L=S["ho_L"],
                  hs_R=1.0, hs_L=1.0, ep_R=S["ep_R"], ep_L=S["ep_L"], cu_R=0.8, cu_L=0.8)),
        (80, dict(hip=back(0.72) + V(0, 0, 0.012), pr=(12, 0, 0), sp=(3, 0, 0), ch=(1, 0, 0), hd=(8, 0, 0),
                  hp_R=lapR + V(0, -0.02, 0.04), hp_L=lapL + V(0, -0.02, 0.04), hs_R=0.0, hs_L=0.0, cu_R=0.7,
                  cu_L=0.7)),
        (89, dict(hip=Sh + V(0, 0, 0.005), pr=(8, 0, 0), hp_R=lapR, hp_L=lapL)),
        (100, S),
    ]


def seiza_up(S, up, kneel):
    """Off the heels: lean forward, the hands slide toward the knees, the hips rise to the tall kneel (26); then
    v1's way up from its tall kneel (its key 32 and on, 6 frames earlier)."""
    lapR, lapL = Vector(S["hp_R"]), Vector(S["hp_L"])
    head = [
        (1, S),
        (8, dict(sp=(3, 0, 0), ch=(2, 0, 0), hd=(2, 0, 0), hp_R=lapR + V(0, -0.04, 0.015),
                 hp_L=lapL + V(0, -0.04, 0.015))),
        (16, dict(hip=Vector(S["hip"]) + V(0, -0.04, 0.07), pr=(16, 0, 0), sp=(7, 0, 0), ch=(3, 0, 0),
                  hp_R=lapR + V(0, -0.08, 0.06), hp_L=lapL + V(0, -0.08, 0.06))),
    ]
    tail = []
    for f, d in up:
        if f < 32:
            continue
        d = dict(d)
        if "pr" in d and f <= 58:
            d["pr"] = (d["pr"][0], d["pr"][1], 0.0)
        tail.append((f - 6, d))
    tail.append((66, dict(fr_R=(55, 0, 0))))
    # the left knee comes up and forward in front, not swept out to the side (as on the way down)
    AL = Vector(S["fo_L"])
    tail.append((42, dict(fo_L=tuple(AL * 0.5 + V(0.02, -0.04, 0.07)), fr_L=(50, 0, 0), kp_L=(0.1, -1.0, -0.7))))
    tail.append((32, dict(hp_L=V(0.30, kneel.y - 0.06, 0.56))))
    return head + tail


def seat_gap(mesh):
    """Lowest seat point (Hips/Spine skin and armour) over the highest foot point (boot, skin on Foot/Toes)
    under it, within 1.5 cm in plan (m; - = into the heels); 1e9 when no foot is under the seat."""
    seat = np.concatenate([mesh.co(o)[i] for o, i in mesh.part("seat").items()])
    feet = []
    for o in mesh.objs:
        idx = np.nonzero(np.isin(mesh.dom[o.name], [sd + b for sd in ("Left", "Right") for b in ("Foot", "Toes")]))[0]
        if len(idx):
            feet.append(mesh.co(o)[idx])
    F = np.concatenate(feet)
    kd = KDTree(len(F))
    for i, p in enumerate(F):
        kd.insert(Vector((p[0], p[1], 0.0)), i)
    kd.balance()
    gap = 1e9
    for p in seat[::2]:
        near = kd.find_range(Vector((p[0], p[1], 0.0)), 0.015)
        if near:
            gap = min(gap, p[2] - max(F[i, 2] for _, i, _ in near))
    return gap


def fold_pen(rig, mesh):
    """Deepest point of each thigh (skin, armour) inside its own shin and boot, and of the shin inside the thigh
    (m): the folded leg of a seiza presses thigh on calf."""
    from mathutils.bvhtree import BVHTree
    out = {}
    for _, sd, _ in SD:
        deep = 0.0
        for a_, b_ in (("UpperLeg", ("LowerLeg", "Foot")), ("LowerLeg", ("UpperLeg",))):
            trees, pts = [], []
            for o in mesh.objs:
                c = mesh.co(o)
                dom = mesh.dom[o.name]
                keep = np.isin(dom, [sd + x for x in b_])
                polys = [p_.vertices[:] for p_ in o.data.polygons if keep[p_.vertices[0]]]
                if polys:
                    trees.append(BVHTree.FromPolygons([Vector(p_) for p_ in c], polys))
                pts.append(c[np.nonzero(dom == sd + a_)[0]][::2])
            for p_ in np.concatenate(pts):
                v = Vector(p_)
                for t in trees:
                    loc, _, _, dist = t.find_nearest(v, 0.04)
                    if loc is not None and dist > deep and inside_rays(t, v):
                        deep = dist
        out[sd] = deep
    return out


def calibrate_seiza(rig, mesh):
    """Knees side by side in front (SEIZA), shins straight back a little in, feet on their tops (v1's kneel),
    then the hips lowered onto the heels (seat_gap) and both hands on the thighs."""
    kx, ky = SEIZA["knee_x"], SEIZA["knee_y"]
    FEM["kneel_shin"] = dict(Right=SEIZA["shin_in"], Left=-SEIZA["shin_in"])
    FEM["shin"]["Right"] = 0.0
    CAL.update(K_Right=V(-kx, ky, 0.0), K_Left=V(kx, ky, 0.0), kneel_az=0.06, hip_z=0.32)
    for sd, sgn in (("Right", -1.0), ("Left", 1.0)):
        CAL["lapS_" + sd] = V(sgn * 0.09, ky + 0.12, 0.30)
        CAL["lapS_ho_" + sd] = hand_eul(sd, (-sgn * 0.25, -0.97, -0.1), (0, 0, -1))
    st = stand()
    for it in range(4):              # the tall kneel: feet on their tops along the shins, cops on the floor
        KR, KL = V(-kx, ky, FEM["kneel_kz"]), V(kx, ky, FEM["kneel_kz"])
        kneel = dict(st, hip=V(0, ky + 0.02, FEM["kneel_kz"] + R["Right"]["thigh"] + 0.035), kn_R=KR, kn_L=KL,
                     kw_R=1.0, kw_L=1.0, pl_R=1.0, pl_L=1.0,
                     fo_R=tuple(kneel_ankle(KR, "Right", CAL["kneel_az"]) - R["Right"]["ankle"]),
                     fo_L=tuple(kneel_ankle(KL, "Left", CAL["kneel_az"]) - R["Left"]["ankle"]),
                     fr_R=CAL.get("kneel_fr_Right", (60, 0, 0)), fr_L=CAL.get("kneel_fr_Left", (60, 0, 0)))
        pose_once(rig, Track([(1, kneel)]).at(1))
        for sd in ("Right", "Left"):
            CAL["kneel_fr_" + sd] = foot_along_shin(rig, sd, 60.0)
        kr, kl = MESH[0].lowest(mesh.part("knee_R")), mesh.lowest(mesh.part("knee_L"))
        print("kneel %d: knee cops R %.1f L %.1f mm, ankles z %.3f %.3f" % (
            it, kr[0] * 1000, kl[0] * 1000, rig.pose.bones["RightFoot"].head.z, rig.pose.bones["LeftFoot"].head.z))
        CAL["kneel_az"] = rig.pose.bones["RightFoot"].head.z
        FEM["kneel_kz"] += FLOOR_GAP["knee"] - min(kr[0], kl[0])
    P = rig.pose.bones
    for it in range(10):
        S = seiza_pose(st)
        pose(rig, Track([(1, S)]).at(1))
        g = seat_gap(mesh)
        fp = fold_pen(rig, mesh)
        bends = [math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
            P[sd + "Foot"].head - P[sd + "LowerLeg"].head)) for sd in ("Right", "Left")]
        print("seiza %d: hips z %.3f, seat over the heels %.1f mm, thigh in shin R %.1f L %.1f mm, knees %.0f / %.0f "
              "deg, hip joint y %.3f, hands in thighs R %.1f L %.1f mm" % (
                  it, CAL["hip_z"], g * 1000, fp["Right"] * 1000, fp["Left"] * 1000, *bends, P["Hips"].head.y,
                  hand_depth("Right")[0] * 1000, hand_depth("Left")[0] * 1000))
        if g < 1e8:
            CAL["hip_z"] += 0.8 * (SEIZA["seat_gap"] - g)
        else:
            CAL["hip_z"] -= 0.02
        for s, sd, sgn in SD:            # palm on the thigh, LAP_GAP over its top, fingers toward the knee
            a, b = P[sd + "UpperLeg"].head, P[sd + "LowerLeg"].head
            q = a.lerp(b, SEIZA["lap_at"])
            th = (b - a).normalized()
            flat = Vector((th.x, th.y, 0.0)).normalized()
            top = max(lap_height(rig, mesh, sd, q + flat * t) for t in (-0.04, 0.0, 0.05, 0.09))
            fing = Matrix.Rotation(math.radians(-sgn * 12), 3, "Z") @ (th + Vector((0, 0, -0.05)))
            CAL["lapS_ho_" + sd] = hand_eul(sd, fing, (0, 0, -1))
            # what the hand still sinks into the thigh (the ray top alone left the palms 13-18 mm in)
            CAL["lap_extra_" + sd] = CAL.get("lap_extra_" + sd, 0.0) + hand_depth(sd)[0] * 0.8
            CAL["lapS_" + sd] = Vector((q.x, q.y, top + LAP_GAP + 0.024 + CAL["lap_extra_" + sd]))
    # what v1's way down and up read from the calibration
    for sd in ("Right", "Left"):
        CAL["A_" + sd] = kneel_ankle(V(CAL["K_" + sd].x, CAL["K_" + sd].y, FEM["kneel_kz"]), sd, CAL["kneel_az"])
        CAL["fr_" + sd] = CAL["kneel_fr_" + sd]
    CAL.update(palm_R=CAL["lapS_Right"], ho_R=CAL["lapS_ho_Right"], lap_L=CAL["lapS_Left"], lap_ho=CAL["lapS_ho_Left"])


def foot_along_shin(rig, sd, plantar, roll=0.0):
    """Foot turn (fr) that keeps the heel pose's foot-to-shin relation with `plantar` deg more point, the shin as
    posed now, rolled `roll` deg about the shin."""
    P = rig.pose.bones
    D = dev(P[sd + "LowerLeg"]) @ dev_ref_shin(sd).inverted()
    lat = D @ Vector((1, 0, 0))
    ax = (P[sd + "Foot"].head - P[sd + "LowerLeg"].head).normalized()
    M = Matrix.Rotation(math.radians(roll), 3, ax) @ Matrix.Rotation(math.radians(plantar), 3, lat) @ D
    return deg_eul(M)


def dev_ref_shin(sd):
    return R[sd]["shin_dev"]


LEG_R = dict(thigh=0.080, knee=0.075, shin=0.065)     # leg radii with armour (cuisse, cop, greave), for the search


def seg_dist(a0, a1, b0, b1, n=16):
    return min((a0.lerp(a1, i / n) - b0.lerp(b1, j / n)).length for i in range(n + 1) for j in range(n + 1))


def fold_legs(rig, st):
    """Thigh and shin directions of both legs (FEM) by grid search: the most room between the legs (axis distance
    less the radii; a leg cannot lie on another on the floor), knees bent 95-125 deg, feet to her left of the
    hips. Hand-picked angles laid the right shin under the left thigh: 30 mm into each other."""
    pose(rig, Track([(1, dict(st, hip=V(FEM["hip"][0], FEM["hip"][1], CAL["hip_z"]), pr=FEM["pr"]))]).at(1))
    P = rig.pose.bones
    H = {sd: P[sd + "UpperLeg"].head.copy() for sd in ("Right", "Left")}
    best = None
    for tR in range(0, 45, 5):
      for tL in range(10, 65, 5):
        for sR in range(-10, 70, 5):
          for sL in range(0, 80, 5):
            for kzL in (0.08, 0.12, 0.16, 0.20):       # the upper leg may rest on the lower one
                    FEM["thigh"].update(Right=float(tR), Left=float(tL))
                    FEM["shin"].update(Right=float(sR), Left=float(sL))
                    KR, AR = leg_from_hip(H["Right"], "Right", 0.08, 0.07)
                    KL, AL = leg_from_hip(H["Left"], "Left", kzL, 0.07)
                    bend = [180 - math.degrees((H[sd] - K).angle(A - K)) for sd, K, A in
                            (("Right", KR, AR), ("Left", KL, AL))]
                    if not all(95 <= x <= 125 for x in bend) or AR.x < H["Right"].x or AL.x < H["Left"].x:
                        continue
                    hR, hL = H["Right"].lerp(KR, 0.35), H["Left"].lerp(KL, 0.35)
                    room = min(seg_dist(hL, KL, KR, AR) - LEG_R["thigh"] - LEG_R["shin"],
                               seg_dist(KL, AL, KR, AR) - 2 * LEG_R["shin"],
                               seg_dist(KL, AL, hR, KR) - LEG_R["shin"] - LEG_R["thigh"],
                               (KL - KR).length - 2 * LEG_R["knee"],
                               seg_dist(hL, KL, hR, KR, 8) - 2 * LEG_R["thigh"])
                    room -= 0.002 * (kzL - 0.08) / 0.04      # rather low: lying, not propped
                    if best is None or room > best[0]:
                        best = (room, tR, tL, sR, sL, bend, kzL)
    room, tR, tL, sR, sL, bend, kzL = best
    FEM["kz_left"] = kzL
    FEM["thigh"].update(Right=float(tR), Left=float(tL))
    FEM["shin"].update(Right=float(sR), Left=float(sL))
    print("fold: thighs R %d L %d, shins R %d L %d deg; left knee at %.2f m; room %.0f mm; knees %.0f / %.0f deg" % (
        tR, tL, sR, sL, kzL, room * 1000, bend[0], bend[1]))


def calibrate_female(rig, mesh):
    """Seat on the right hip (and the lying right thigh) on the floor, knees and feet from the hips (leg_from_hip),
    feet along their shins, the right hand flat beside the hip from the shoulder, the left hand on the lap."""
    CAL.update(hip_z=0.15, kz_Right=0.08, kz_Left=0.08, az_Right=0.07, az_Left=0.07, hand_z=0.03, kneel_az=0.06,
               palm_R=V(-0.42, 0.62, 0.03), ho_R=hand_eul("Right", (-0.85, -0.5, 0), (0, 0, -1)),
               lap_L=V(0.05, 0.30, 0.25), lap_ho=hand_eul("Left", (0.5, -0.85, -0.2), (0, 0, -1)))
    for sd in ("Right", "Left"):
        CAL["fr_" + sd] = (0.0, 0.0, 0.0)
    body = mesh.objs[0]
    st = stand()
    fold_legs(rig, st)
    for it in range(10):
        # hip joints of the seated pelvis, legs laid out from them
        pose(rig, Track([(1, dict(st, hip=V(FEM["hip"][0], FEM["hip"][1], CAL["hip_z"]), pr=FEM["pr"]))]).at(1))
        P = rig.pose.bones
        for sd in ("Right", "Left"):
            K, A = leg_from_hip(P[sd + "UpperLeg"].head.copy(), sd, CAL["kz_" + sd], CAL["az_" + sd])
            CAL["K_" + sd], CAL["A_" + sd] = K, A
        S = keys_female(S_only=True)
        pose_once(rig, Track([(1, S)]).at(1))
        seat = min(mesh.lowest(mesh.part(n))[0] for n in ("seat", "thigh_R", "thigh_L"))
        kr, kl = mesh.lowest(mesh.part("knee_R")), mesh.lowest(mesh.part("knee_L"))
        hr = mesh.lowest({o: i[np.isin(mesh.dom[o.name][i], ["RightHand", "RightThumbProximal"])]
                          for o, i in mesh.part("hand_R").items()})
        sh = P["RightUpperArm"].head.copy()
        knee_miss = max((P[sd + "LowerLeg"].head - Vector(S["kn_" + s])).length for s, sd, _ in SD)
        bends = [math.degrees((P[sd + "LowerLeg"].head - P[sd + "UpperLeg"].head).angle(
            P[sd + "Foot"].head - P[sd + "LowerLeg"].head)) for sd in ("Right", "Left")]
        print("calibrate %d: seat/thighs %.1f mm, knee cop R %.1f L %.1f mm, knee miss %.1f mm, hand R %.1f mm; "
              "knees bent %.0f / %.0f deg; right shoulder %s" % (
                  it, seat * 1000, kr[0] * 1000, kl[0] * 1000, knee_miss * 1000, hr[0] * 1000, bends[0], bends[1],
                  tuple(round(x, 3) for x in sh)))
        CAL["hip_z"] += FLOOR_GAP["seat"] - seat
        CAL["kz_Right"] += FLOOR_GAP["knee"] - kr[0]
        if FEM.get("kz_left", 0.08) <= 0.08:
            CAL["kz_Left"] += FLOOR_GAP["knee"] - kl[0]
        else:
            CAL["kz_Left"] = FEM["kz_left"]
        for sd in ("Right", "Left"):
            CAL["az_" + sd] = P[sd + "Foot"].head.z
            CAL["fr_" + sd] = foot_along_shin(rig, sd, FEM["foot_plantar"])
        CAL["hand_z"] += FLOOR_GAP["hand"] - hr[0]
        reach = HAND_REACH * R["Right"]["arm_len"]
        flat = math.sqrt(max(0.0, reach ** 2 - (sh.z - CAL["hand_z"]) ** 2))
        wrist = Vector((sh.x, sh.y, CAL["hand_z"])) + Vector((-0.85, 0.2, 0.0)).normalized() * flat
        CAL["palm_R"] = wrist + eul(S["ho_R"]) @ R["Right"]["palm_off"]
        level_hand(mesh, body, "Right", "ho_R")
        a, b = P["LeftUpperLeg"].head, P["LeftLowerLeg"].head
        q = a.lerp(b, 0.6)
        thigh = (b - a).normalized()
        flat = Vector((thigh.x, thigh.y, 0.0)).normalized()
        # under the whole hand (palm and fingers), not one point: with fingers pointing down the thigh's side
        # and one ray, the lap hand sank 2 cm into the thigh
        top = max(lap_height(rig, mesh, "Left", q + flat * t) for t in (-0.04, 0.0, 0.05, 0.10))
        top = max(top, q.z + 0.05)
        CAL["lap_ho"] = hand_eul("Left", thigh + Vector((0, 0, -0.05)), (0, 0, -1))     # along the thigh's slope
        CAL["lap_L"] = Vector((q.x, q.y, top + LAP_GAP + 0.024))
    # kneeling: feet on their tops along the (same) shins
    S = keys_female(S_only=True)
    kz = FEM["kneel_kz"]
    kneel = dict(S, hip=V((CAL["K_Right"].x + CAL["K_Left"].x) / 2, (CAL["K_Right"].y + CAL["K_Left"].y) / 2 + 0.02,
                          kz + R["Right"]["thigh"] + 0.035), pr=(0, -2, 14),
                 kn_R=V(CAL["K_Right"].x, CAL["K_Right"].y, kz), kn_L=V(CAL["K_Left"].x, CAL["K_Left"].y, kz),
                 fo_R=tuple(kneel_ankle(V(CAL["K_Right"].x, CAL["K_Right"].y, kz), "Right", CAL["kneel_az"]) - R["Right"]["ankle"]),
                 fo_L=tuple(kneel_ankle(V(CAL["K_Left"].x, CAL["K_Left"].y, kz), "Left", CAL["kneel_az"]) - R["Left"]["ankle"]),
                 hp_R=R["Right"]["palm"], hp_L=R["Left"]["palm"])
    for it in range(4):
        kneel["kn_R"] = V(CAL["K_Right"].x, CAL["K_Right"].y, FEM["kneel_kz"])
        kneel["kn_L"] = V(CAL["K_Left"].x, CAL["K_Left"].y, FEM["kneel_kz"])
        kneel["hip"] = V(kneel["hip"].x, kneel["hip"].y, FEM["kneel_kz"] + R["Right"]["thigh"] + 0.035)
        pose_once(rig, Track([(1, kneel)]).at(1))
        for sd in ("Right", "Left"):
            CAL["kneel_fr_" + sd] = foot_along_shin(rig, sd, 60.0)
        kneel["fr_R"], kneel["fr_L"] = CAL["kneel_fr_Right"], CAL["kneel_fr_Left"]
        kr, kl = mesh.lowest(mesh.part("knee_R")), mesh.lowest(mesh.part("knee_L"))
        print("kneel %d: knee cops R %.1f L %.1f mm, ankles z %.3f %.3f" % (
            it, kr[0] * 1000, kl[0] * 1000, rig.pose.bones["RightFoot"].head.z, rig.pose.bones["LeftFoot"].head.z))
        CAL["kneel_az"] = rig.pose.bones["RightFoot"].head.z
        FEM["kneel_kz"] += FLOOR_GAP["knee"] - min(kr[0], kl[0])
    print("female: knees R %s L %s, ankles R %s L %s, seat z %.3f" % (
        tuple(round(x, 3) for x in CAL["K_Right"]), tuple(round(x, 3) for x in CAL["K_Left"]),
        tuple(round(x, 3) for x in CAL["A_Right"]), tuple(round(x, 3) for x in CAL["A_Left"]), CAL["hip_z"]))


# ------------------------------------------------------------------ idle

def idle_track(S):
    """Seated loop of LOOP frames from S: breathing twice, a slow look round and a glance, the trunk easing
    over the support arm, the free hand's fingers. Every term is 0 with 0 speed at frame 1 (sin*sin or
    1 - cos), so the loop starts on S at rest and closes on itself."""
    base = Track([(1, S)]).at(1)
    om = 2 * math.pi / LOOP
    sup = IDLE["support"]          # side of the hand on the floor (+1 left)

    def at(t):
        x = (t - 1) * om
        b = 0.5 * (1 - math.cos(2 * x))                    # breath, 0 exhaled
        look = math.sin(x) * math.sin(2 * x) / 0.77         # -1..1: one way, the other, back
        glance = math.sin(1.5 * x) ** 2 * math.sin(3 * x)   # a short look in between
        ease = math.sin(x) ** 2                             # trunk over the support arm and back
        d = dict(base)

        def add(k, v):
            d[k] = tuple(a + c for a, c in zip(d[k], v))
        add("uc", (-1.6 * b, 0, 0))
        add("ch", (-0.6 * b + 1.2 * ease, sup * 1.0 * ease, 0))
        add("nk", (1.2 * b, 0, 2.0 * look))
        add("hd", (0.6 * b - 2.5 * glance, -1.5 * look, IDLE["look"] * look + 3.0 * glance))
        for s, sd, sgn in SD:
            add("sh_" + s, (0, sgn * -1.2 * b, 0))
        fs = IDLE["free"]
        add("cu_" + fs, (0.12 * math.sin(x) * math.sin(2 * x) + 0.08 * b,))
        return d
    return at


IDLE = {}


# ------------------------------------------------------------------ building the clips

TRACKING = [False]


def build(rig, track, n, name=""):
    """Frames 1..n; the arm swivel follows from the frame before (also across clips, built in order SitDown,
    SitIdle, StandUp, so the seams stay exact)."""
    if isinstance(track, Track) and not track.local:
        track.localize(rig)
    TRACKING[0] = True
    out, bad = [], []
    for f in range(1, n + 1):
        am, lm = pose(rig, track(f) if callable(track) else track.at(f))
        if am > 0.002 or lm > 0.002:
            bad.append("%d:%.0f%s/%.0f" % (f, am * 1000, STATS["arm_side"], lm * 1000))
        out.append(bases_of(rig))
    TRACKING[0] = False
    if bad:
        print("IK misses in %s (frame:arm/leg mm): %s" % (name, " ".join(bad)))
    return out


def key_clip(rig, bases, name, loop=False):
    rig.animation_data_clear()
    prev = {}
    seq = bases + ([bases[0]] if loop else [])
    for f, b in enumerate(seq, 1):
        w.set_bases(rig, b)
        for n in KEYED:
            pb = rig.pose.bones[n]
            q = pb.rotation_quaternion.copy()
            if n in prev and q.dot(prev[n]) < 0:
                q.negate()
                pb.rotation_quaternion = q
            prev[n] = q
            pb.keyframe_insert("rotation_quaternion", frame=f, group=n)
            if n == "Hips":
                pb.keyframe_insert("location", frame=f, group=n)
    act = rig.animation_data.action
    act.name, act.use_fake_user = name, True
    return act


def seam(a, b):
    """Largest bone rotation (deg) and hips move (mm) between two bases."""
    rot = max(math.degrees(a[n].to_quaternion().rotation_difference(b[n].to_quaternion()).angle) for n in KEYED)
    mv = (a["Hips"].translation - b["Hips"].translation).length * 1000
    return rot, mv


# ------------------------------------------------------------------ checks

def report(rig, mesh, clips, contacts):
    """Per clip: lowest point of every piece (no mesh under the floor), contact slide while planted, knee bend,
    ankle bend, IK misses."""
    P = rig.pose.bones
    for name, bases in clips.items():
        low = {}
        knee = {"Left": [], "Right": []}
        ankle = {"Left": [], "Right": []}
        track = {}
        for f, b in enumerate(bases, 1):
            w.set_bases(rig, b)
            for o in mesh.objs:
                c = mesh.co(o)
                i = int(np.argmin(c[:, 2]))
                if c[i, 2] < low.get(o.name, (1e9,))[0]:
                    low[o.name] = (c[i, 2], f, mesh.dom[o.name][i])
            for sd in knee:
                th, sh = P[sd + "UpperLeg"], P[sd + "LowerLeg"]
                knee[sd].append(math.degrees((sh.head - th.head).angle(P[sd + "Foot"].head - sh.head)))
                dfoot = P[sd + "Foot"].matrix.to_3x3() @ R[sd]["foot"].inverted()
                ankle[sd].append(math.degrees((P[sd + "Foot"].head - sh.head).angle(
                    dfoot @ (R[sd]["ankle"] - R[sd]["ball"]))) - R[sd]["ankle_ang"])
            for cname, (part, f0, f1) in contacts.get(name, {}).items():
                if f0 <= f <= f1:
                    pts = part() if callable(part) else np.concatenate([mesh.co(o)[i] for o, i in part.items()])
                    if f == f0:
                        sel = np.nonzero(pts[:, 2] < pts[:, 2].min() + 0.004)[0]
                        track[cname] = (sel, pts[sel].copy(), [])
                    sel, p0, rows = track[cname]
                    dd = pts[sel] - p0
                    on = pts[sel][:, 2] < pts[:, 2].min() + 0.003      # still touching: slide counts only there
                    sl = np.sqrt(dd[on, 0] ** 2 + dd[on, 1] ** 2).max() if on.any() else 0.0
                    rows.append((sl, pts[sel][:, 2].min(), pts[:, 2].min(), int(on.sum())))
        print("== %s (%d frames)" % (name, len(bases)))
        for o, (z, f, bone) in sorted(low.items(), key=lambda x: x[1][0]):
            flag = "  <-- UNDER THE FLOOR" if z < R["floor"] - 0.001 else ""
            print("   lowest %-24s %+6.1f mm at frame %d (%s)%s" % (o, z * 1000, f, bone, flag))
        for sd in knee:
            i = max(range(len(knee[sd])), key=lambda k: knee[sd][k])
            print("   %s knee bend %.0f..%.0f deg (most at frame %d); ankle vs standing %.0f..%.0f deg (- = toes toward the shin)" % (
                sd, min(knee[sd]), knee[sd][i], i + 1, min(ankle[sd]), max(ankle[sd])))
            print("     per 4 frames:", " ".join("%d:%.0f" % (k + 1, knee[sd][k]) for k in range(0, len(knee[sd]), 4)))
        for cname, (sel, p0, rows) in track.items():
            f0 = contacts[name][cname][1]
            bad = ["%d:%.1f/%.1f" % (f0 + i, r[0] * 1000, r[2] * 1000) for i, r in enumerate(rows) if r[0] > 0.001 or r[2] > 0.004]
            if bad:
                print("     %s frame:slide/lowest mm %s" % (cname, " ".join(bad[:40])))
            print("   contact %-9s frames %d-%d: slide of the touching vertices <= %.2f mm; part lowest %.1f..%.1f mm; "
                  "touching %d..%d of %d" % (
                      cname, contacts[name][cname][1], contacts[name][cname][2], max(r[0] for r in rows) * 1000,
                      min(r[2] for r in rows) * 1000, max(r[2] for r in rows) * 1000, min(r[3] for r in rows),
                      max(r[3] for r in rows), len(sel)))


def foot_bone_pts(rig, sd):
    """Sole and toe points carried rigidly by the Foot and Toes bones (what the boot does in Unity once
    HeavyArmour.ShoeOnFoot moves its shin weight to the foot): the foot's own slide, without skinning."""
    c, P = R[sd], rig.pose.bones
    out = []
    for pts, b, ref in ((c["foot_pts"], "Foot", c["foot4"]), (c["toe_pts"], "Toes", c["toes4"])):
        sole = pts[pts[:, 2] < R["floor"] + 0.012]
        if len(sole):
            M = P[sd + b].matrix @ ref.inverted()
            out.append(sole @ np.array(M.to_3x3()).T + np.array(M.translation))
    return np.concatenate(out)


def finger_heights(rig, mesh, s, bases, frames):
    """Fingertip (distal) lowest point per finger over the floor, for the hand on the floor."""
    sd = dict((a, b) for a, b, _ in SD)[s]
    body = mesh.objs[0]
    dom = mesh.dom[body.name]
    out = {}
    for f in frames:
        w.set_bases(rig, bases[f - 1])
        c = mesh.co(body)
        out[f] = {fg: c[np.nonzero(dom == sd + fg + "Distal")[0]][:, 2].min() * 1000 for fg in RELAX}
        out[f]["palm"] = c[np.nonzero(dom == sd + "Hand")[0]][:, 2].min() * 1000
    for f, r in out.items():
        print("   fingers %s frame %d (mm over the floor): %s" % (s, f, " ".join("%s %.1f" % (k, v) for k, v in r.items())))


def inside_rays(tree, p):
    """p inside a closed piece: an odd number of crossings both straight up and straight out along +X (normals
    are not trusted: the kit's mirrored pieces have them reversed)."""
    for d in (Vector((0, 0, 1)), Vector((1, 0, 0))):
        n, o = 0, p.copy()
        for _ in range(24):
            hit = tree.ray_cast(o, d, 3.0)[0]
            if hit is None:
                break
            n += 1
            o = hit + d * 1e-5
        if n % 2 == 0:
            return False
    return True


def limb_gap(rig, mesh, bases, label, step=2):
    """Deepest point of each arm (upper arm, forearm, hand: skin and armour) inside the legs and the hip lames
    (faces of thighs, knees, shins; inside = odd ray crossings, within 3 cm of a face), per frame.
    Vertex-to-vertex distance only told 'touching' (0-1 mm) for a forearm resting on a knee cop."""
    from mathutils.bvhtree import BVHTree
    arm_b = ("UpperArm", "LowerArm", "Hand") + tuple(f + j for f in RELAX for j in w.JOINTS)
    leg_b = [sd + b for sd in ("Left", "Right") for b in ("UpperLeg", "LowerLeg", "Foot")]
    arms, legs = {"L": [], "R": []}, []
    for o in mesh.objs:
        dom = mesh.dom[o.name]
        for s_, sd, _ in SD:
            idx = np.nonzero(np.isin(dom, [sd + b for b in arm_b]))[0]
            if len(idx):
                arms[s_].append((o, idx))
        keep = np.isin(dom, leg_b)
        polys = [p_.vertices[:] for p_ in o.data.polygons if keep[p_.vertices[0]]]
        if polys:
            legs.append((o, polys))
    out = {"L": [], "R": []}
    for f in range(1, len(bases) + 1, step):
        w.set_bases(rig, bases[f - 1])
        cache = {o.name: mesh.co(o) for o in mesh.objs}
        trees = [BVHTree.FromPolygons([Vector(p_) for p_ in cache[o.name]], polys) for o, polys in legs]
        for s_ in out:
            deep, where = 0.0, None
            for o, idx in arms[s_]:
                for p_ in cache[o.name][idx][::2]:
                    v = Vector(p_)
                    for t in trees:
                        loc, nrm, _, dist = t.find_nearest(v, 0.03)
                        if loc is not None and dist > deep and inside_rays(t, v):
                            deep, where = dist, (o.name, tuple(round(x, 2) for x in p_))
            out[s_].append((f, deep, where))
    for s_, rows in out.items():
        worst = max(rows, key=lambda r: r[1])
        bad = [r for r in rows if r[1] > 0.002]
        print("   arm %s inside legs (%s): deepest %.1f mm at frame %d %s; over 2 mm at %s" % (
            s_, label, worst[1] * 1000, worst[0], worst[2],
            " ".join("%d:%.0f" % (r[0], r[1] * 1000) for r in bad[:30]) or "none"))
    return out


def leg_pen(rig, mesh, bases, label, step=3):
    """Deepest point of one leg (skin and armour, thigh down) inside the other one, per frame (folded legs lie
    against each other: vertex distance only says 'touching')."""
    from mathutils.bvhtree import BVHTree
    bones = ("UpperLeg", "LowerLeg", "Foot", "Toes")
    sets = {sd: [] for _, sd, _ in SD}
    faces = {sd: [] for _, sd, _ in SD}
    for o in mesh.objs:
        dom = mesh.dom[o.name]
        for _, sd, _ in SD:
            names = [sd + b_ for b_ in bones]
            keep = np.isin(dom, names)
            idx = np.nonzero(keep)[0]
            if len(idx):
                sets[sd].append((o, idx))
            polys = [p_.vertices[:] for p_ in o.data.polygons if keep[p_.vertices[0]]]
            if polys:
                faces[sd].append((o, polys))
    rows = []
    for f in range(1, len(bases) + 1, step):
        w.set_bases(rig, bases[f - 1])
        cache = {o.name: mesh.co(o) for o in mesh.objs}
        deep, where = 0.0, None
        for a_, b_ in (("Left", "Right"), ("Right", "Left")):
            trees = [BVHTree.FromPolygons([Vector(p_) for p_ in cache[o.name]], polys) for o, polys in faces[b_]]
            for o, idx in sets[a_]:
                for p_ in cache[o.name][idx][::2]:
                    v = Vector(p_)
                    for t in trees:
                        loc, _, _, dist = t.find_nearest(v, 0.03)
                        if loc is not None and dist > deep and inside_rays(t, v):
                            deep, where = dist, (a_, o.name, tuple(round(x, 2) for x in p_))
        rows.append((f, deep, where))
    worst = max(rows, key=lambda r: r[1])
    print("   legs into each other (%s): deepest %.1f mm at frame %d %s; over 2 mm at %s" % (
        label, worst[1] * 1000, worst[0], worst[2], " ".join("%d:%.0f" % (r[0], r[1] * 1000) for r in rows if r[1] > 0.002) or "none"))


def leg_gaps(rig, legs, bases, label):
    old = w.CYCLE
    w.CYCLE = len(bases)
    print("   legs (%s):" % label, end=" ")
    gaps, _ = w.leg_gap(rig, legs, bases)
    w.CYCLE = old
    return gaps


MOVE_BONES = ("Hips", "Spine", "Chest", "Head", "LeftUpperArm", "RightUpperArm", "LowerArmL", "LowerArmR")


def motion_report(rig, clips):
    """Per clip and bone: speed per frame (world turn deg/frame; Hips also mm/frame) and the stops inside a
    motion: a local speed minimum under DIP of both the peaks around it (within 15 frames, each over 0.4
    deg/frame). Keys where every channel stops show as one dip per key (the v1 'robotic' look). Arms: forearm
    twist about its own axis against the upper arm, and the wrist (hand against forearm): twist, flex,
    deviation, all from the rest (T, palms down)."""
    P = rig.pose.bones
    names = {"LowerArmL": "LeftLowerArm", "LowerArmR": "RightLowerArm"}
    out = {}
    for name, bases in clips.items():
        rots = {b: [] for b in MOVE_BONES}
        hip = []
        arm = {sd: [] for sd in ("Left", "Right")}
        for b in bases:
            w.set_bases(rig, b)
            for bn in MOVE_BONES:
                rots[bn].append(dev(P[names.get(bn, bn)]).to_quaternion())
            hip.append(P["Hips"].head.copy())
            for sd in arm:
                arm[sd].append(arm_angles(sd, *(dev(P[sd + n]) for n in ("UpperArm", "LowerArm", "Hand"))))
        sp = {bn: [0.0] + [math.degrees(min(x, 2 * math.pi - x)) for x in
                           (r[i - 1].rotation_difference(r[i]).angle for i in range(1, len(r)))]
              for bn, r in rots.items()}
        sp["HipsLoc"] = [0.0] + [(hip[i] - hip[i - 1]).length * 1000 / 5 for i in range(1, len(hip))]  # 5 mm ~ 1 deg
        dips = {}
        for bn, v in sp.items():
            dl = []
            for i in range(2, len(v) - 2):
                if not (v[i] <= v[i - 1] and v[i] <= v[i + 1]):
                    continue
                a, b_ = max(v[max(1, i - 15):i]), max(v[i + 1:i + 16])
                if min(a, b_) > 0.4 and v[i] < DIP * min(a, b_):
                    dl.append(i + 1)
            runs = []                     # consecutive stopped frames are one stop (a hold): first-last
            for f in dl:
                if runs and f == runs[-1][1] + 1:
                    runs[-1][1] = f
                else:
                    runs.append([f, f])
            dips[bn] = ["%d" % a if a == b else "%d-%d" % (a, b) for a, b in runs]
        out[name] = (sp, dips, arm)
        print("== motion %s: stops inside a motion (frame list), peak speed deg/frame" % name)
        for bn, dl in dips.items():
            print("   %-13s %2d stops, peak %.1f: %s" % (bn, len(dl), max(sp[bn]), " ".join(map(str, dl))))
            fast = [i + 1 for i, v in enumerate(sp[bn]) if v > 15]
            if fast:
                print("     over 15 deg/frame at", " ".join("%d:%.0f" % (f, sp[bn][f - 1]) for f in fast[:20]))
        for sd, rows in arm.items():
            a_ = np.array(rows)
            jump = np.abs(np.diff(a_, axis=0)).max(axis=0) if len(a_) > 1 else np.zeros(4)
            print("   %s supination %.0f..%.0f, wrist twist %.0f..%.0f, flex %.0f..%.0f, ulnar %.0f..%.0f deg; "
                  "most per frame %.1f / %.1f / %.1f / %.1f; past the range (>3 deg) %d frames" % (sd, a_[:, 0].min(),
                  a_[:, 0].max(), a_[:, 1].min(), a_[:, 1].max(), a_[:, 2].min(), a_[:, 2].max(), a_[:, 3].min(),
                  a_[:, 3].max(), *jump, sum(wrist_excess(r) > 9 for r in rows)))
            big = [i + 2 for i in range(len(a_) - 1) if np.abs(a_[i + 1] - a_[i]).max() > 12]
            if big:
                print("     jumps over 12 deg/frame at", " ".join(
                    "%d(%s)" % (f, "/".join("%.0f" % x for x in a_[f - 1])) for f in big[:20]))
    return out


DIP = 0.35


def bases_from_blend(path):
    """{action name: [bases per frame]} of a saved sentarse .blend (to measure an older version)."""
    bpy.ops.wm.open_mainfile(filepath=path)
    rig = next(o for o in bpy.data.objects if o.type == "ARMATURE")
    rig.animation_data_create()
    out = {}
    for a in bpy.data.actions:
        if not a.name.startswith("AN_"):
            continue
        rig.animation_data.action = a
        f0, f1 = (int(x) for x in a.frame_range)
        seq = []
        for f in range(f0, f1 + 1):
            bpy.context.scene.frame_set(f)
            seq.append(bases_of(rig))
        out[a.name.split("_")[-1]] = seq
    return rig, out


# ------------------------------------------------------------------ video and close-ups

def tile_at(rig, rz, text, path, pivot, ortho):
    """ap.tile with a pivot anywhere (turned with the rig) for close-ups."""
    scene = bpy.context.scene
    rig.rotation_mode = "XYZ"
    rig.rotation_euler = (0, 0, math.radians(rz))
    bpy.context.view_layer.update()
    if isinstance(pivot, str):                 # follow a bone
        pivot = rig.pose.bones[pivot].head.copy()
    pv = Matrix.Rotation(math.radians(rz), 3, "Z") @ Vector(pivot)
    cam = scene.camera
    cam.data.ortho_scale = ortho
    cam.location = pv + Vector((0, -20, 0))
    cam.rotation_euler = (math.radians(90), 0, 0)
    scene.render.resolution_x = scene.render.resolution_y = 420
    lbl = pg.label_obj(text)
    lbl.data.size = ortho * 0.05
    lbl.location = pv + Vector((0, -5, -ortho / 2 + ortho * 0.02))
    lbl.rotation_euler = (math.radians(90), 0, 0)
    scene.render.filepath = path
    bpy.ops.render.render(write_still=True)
    bpy.data.objects.remove(lbl)
    rig.rotation_euler = (0, 0, 0)


def closeups(rig, seq, marks, name, views):
    """Contact sheets: views = [(label, rz, pivot, ortho)], frames = marks."""
    d = os.path.join(w.OUT, "_cerca")
    os.makedirs(d, exist_ok=True)
    for lab, rz, piv, ortho in views:
        paths = []
        for f in marks:
            w.set_bases(rig, seq[f - 1][0])
            seq[f - 1][1]()
            p = os.path.join(d, "%s_%s_%03d.png" % (name, lab, f))
            tile_at(rig, rz, "%s %d" % (lab, f), p, piv, ortho)
            paths.append(p)
        rows = [paths[i:i + 6] for i in range(0, len(paths), 6)]
        pg.stitch(rows, os.path.join(d, "%s_%s.png" % (name, lab)))
    print("close-ups in", os.path.abspath(d))


def video(rig, seq, panels, skirt=None, st=None, resume=False):
    """Frames f0001..: panels [[(label, rz, use_sim)]], seq = [(bases, extra setter)]. resume: keep the frames
    already made (Blender sometimes dies reading a just-written tile PNG in OpenImageIO, seen twice with other
    Blender runs going: rerun with 'resume')."""
    tiles, cmp = os.path.join(w.OUT, "_video"), os.path.join(w.OUT, "_tres_cuartos")
    for dd in (tiles, cmp):
        if not resume:
            shutil.rmtree(dd, ignore_errors=True)
        os.makedirs(dd, exist_ok=True)
    for n, (b, extra, sim, lab0) in enumerate(seq):
        if resume and os.path.exists(os.path.join(tiles, "f%04d.png" % (n + 1))) and                 os.path.exists(os.path.join(cmp, "f%04d.png" % (n + 1))):
            continue
        w.set_bases(rig, b)
        extra()
        if st is not None:
            st.data.vertices.foreach_set("co", [x for p in sim for x in p])
            st.data.update()
        rows = []
        for i, row in enumerate(panels):
            line = []
            for j, (lab, rz, use_sim) in enumerate(row):
                if st is not None:
                    skirt.hide_render, st.hide_render = use_sim, not use_sim
                path = os.path.join(tiles, "t_%d%d.png" % (i, j))
                tile_at(rig, rz, "%s, %s, %s" % (w.LABEL, lab, lab0), path, V(0, 0.3, 0.62), 2.0)
                if (i, j) == ((0, 1) if st is not None else (0, 0)):
                    shutil.copy(path, os.path.join(cmp, "f%04d.png" % (n + 1)))
                line.append(path)
            rows.append(line)
        pg.stitch(rows, os.path.join(tiles, "f%04d.png" % (n + 1)))
    if st is not None:
        skirt.hide_render = False
    print("frames in", os.path.abspath(tiles))


def side_by_side():
    src = {sx: os.path.join(ANIM, "sentarse_" + sx, "_tres_cuartos") for sx in ("m", "f")}
    have = {sx: sorted(x for x in os.listdir(d) if x.startswith("f")) for sx, d in src.items()}
    n = max(len(v) for v in have.values())
    out = os.path.join(ANIM, "sentarse_m_vs_f")
    shutil.rmtree(out, ignore_errors=True)
    os.makedirs(out)
    for k in range(n):
        pg.stitch([[os.path.join(src[sx], have[sx][min(k, len(have[sx]) - 1)]) for sx in ("m", "f")]],
                  os.path.join(out, "f%04d.png" % (k + 1)))
    print("side by side frames in", os.path.abspath(out))


def skirt_report(rig, mesh, skirt, seq, sims, sit):
    """The skirt against the floor: skinned (with the Sit keys driven as Unity does) and simulated; skinned
    without the keys too. A long skirt skinned to the thighs goes far under a floor seat: Unity Cloth can only
    stray maxDistance (libre x 0.15 m) from it."""
    kb = skirt.data.shape_keys.key_blocks if skirt.data.shape_keys else {}
    rows = []
    for i, (b, _, _, lab) in enumerate(seq):
        if i % 4:
            continue
        w.set_bases(rig, b)
        for k in kb:
            if k.name.startswith("Sit"):
                k.value = 0.0
        bpy.context.view_layer.update()
        z0 = mesh.co(skirt)[:, 2]
        sit()
        bpy.context.view_layer.update()
        z1 = mesh.co(skirt)[:, 2]
        zs = np.array(sims[i])[:, 2]
        rows.append((i + 1, lab, z0.min(), z1.min(), zs.min(), int((z1 < -0.01).sum()), int((zs < -0.003).sum())))
    worst = min(rows, key=lambda r: r[3])
    print("skirt vs floor (seq frame, phase, lowest skinned / skinned+Sit / simulated m; vertices under: skinned+Sit >1 cm, "
          "simulated >3 mm): worst skinned+Sit %s" % (worst,))
    for r in rows[::6]:
        print("   %d %s: %.3f / %.3f / %.3f; under %d / %d" % r)


# ------------------------------------------------------------------ export

def export_clips(rig, acts):
    """Rig + the three takes (no meshes), facing +Z for Unity; reimported to check."""
    path = os.path.join(w.OUT, "AN_humano_%s_Sentarse.fbx" % w.TAG)
    for a in bpy.data.actions:
        if a not in acts:
            bpy.data.actions.remove(a)
    rig.animation_data_create().action = acts[0]
    rig.data.transform(Matrix.Rotation(math.pi, 4, "Z"))
    bpy.context.view_layer.objects.active = rig
    bpy.ops.object.mode_set(mode="EDIT")
    bpy.ops.object.mode_set(mode="OBJECT")
    for o in bpy.context.scene.objects:
        o.select_set(o == rig)
    bpy.ops.export_scene.fbx(
        filepath=path, use_selection=True, object_types={"ARMATURE"},
        apply_unit_scale=True, apply_scale_options="FBX_SCALE_ALL",
        bake_space_transform=False, axis_forward="-Z", axis_up="Y",
        add_leaf_bones=False, use_armature_deform_only=True,
        armature_nodetype="NULL", primary_bone_axis="Y", secondary_bone_axis="X",
        bake_anim=True, bake_anim_use_all_actions=True, bake_anim_use_nla_strips=False,
        bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.0,
        use_custom_props=False, use_metadata=False)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    bpy.ops.import_scene.fbx(filepath=path)
    arms = [o for o in bpy.data.objects if o.type == "ARMATURE"]
    assert len(arms) == 1, arms
    print("verify clip:", path, "bones", len(arms[0].data.bones),
          "actions", [(a.name, tuple(a.frame_range)) for a in bpy.data.actions])


# ------------------------------------------------------------------ cloth

def sim_seq(body, rig, skirt, seq_bases, warm=30):
    """The kit's cloth (fll.SIT_SIM: only the band under the anchor pinned) over warm standing frames and the
    whole sequence, with the kit's leg capsules and hip cone, forearm and hand capsules (as Unity) and a floor
    plane. Returns world points per sequence frame."""
    sk = fll.SIT_SIM
    scene = bpy.context.scene
    rig.animation_data_clear()
    pg.reset_pose(rig)
    cols = fll.colliders(body, rig)
    bn = rig.data.bones
    for sd in ("Left", "Right"):
        for b0, b1, r0, r1 in (("LowerArm", "Hand", 0.040, 0.032), ("Hand", "MiddleIntermediate", 0.030, 0.022)):
            cols.append(fll._sphere_pair(bn[sd + b0].head_local, bn[sd + b1].head_local, r0, r1, sd + b0,
                                         "col_%s_%s" % (b0, sd), rig))
    bpy.ops.mesh.primitive_plane_add(size=6.0, location=(0, 0, 0))
    floor = bpy.context.active_object
    floor.name = "suelo_col"
    floor.modifiers.new("Collision", "COLLISION")
    floor.collision.thickness_outer = 0.003
    floor.collision.cloth_friction = 20.0
    floor.hide_render = True
    cols.append(floor)
    skirt.hide_viewport = True
    c = skirt.copy()
    c.data = skirt.data.copy()
    c.name = "falda_sim"
    scene.collection.objects.link(c)
    c.hide_viewport = False
    for kb in (c.data.shape_keys.key_blocks if c.data.shape_keys else []):
        kb.value = 0.0
    lib = c.data.color_attributes[fll.at.FREE_ATTR]
    pin = c.vertex_groups.new(name="pin")
    for i, d in enumerate(lib.data):
        wgt = max(0.0, 1.0 - d.color[0] / sk["pin_span"])
        if wgt > 1e-3:
            pin.add([i], wgt, "REPLACE")
    m = c.modifiers.new("Cloth", "CLOTH")
    s = m.settings
    s.quality, s.mass, s.air_damping = sk["quality"], sk["mass"], sk["air"]
    s.tension_stiffness = s.compression_stiffness = s.shear_stiffness = sk["tension"]
    s.bending_stiffness = sk["bending"]
    s.vertex_group_mass = "pin"
    s.pin_stiffness = 1.0
    m.collision_settings.distance_min = sk["dist"]
    m.collision_settings.use_self_collision = False
    end = warm + len(seq_bases)
    m.point_cache.frame_start, m.point_cache.frame_end = 1, end
    out = []
    scene.frame_set(1)
    t0 = time.time()
    for f in range(1, end + 1):
        w.set_bases(rig, seq_bases[0] if f <= warm else seq_bases[f - 1 - warm])
        scene.frame_set(f)
        if f > warm:
            ev = c.evaluated_get(bpy.context.evaluated_depsgraph_get())
            out.append([c.matrix_world @ v.co for v in ev.to_mesh().vertices])
            ev.to_mesh_clear()
    print("cloth: %d frames in %.0f s" % (end, time.time() - t0))
    bpy.data.objects.remove(c)
    for o in cols:
        bpy.data.objects.remove(o)
    skirt.hide_viewport = False
    return out


# ------------------------------------------------------------------ main

SEX = dict(
    m=dict(KIT="gotica_conjunto_m", BODY="humano_m", BOOT="gotica_grebas_m", KNEES="gotica_rodilleras_m",
           SKIRT="gotica_faldar_m", HEELS=False, TAG="m", LABEL="hombre", ARM_OPEN=3.0, HEEL_HALF=0.03, PIVOT="auto"),
    f=dict(KIT="falda_larga_v3", BODY="humano_f", BOOT="grebas", KNEES="rodilleras",
           SKIRT="falda_larga_v3", HEELS=True, TAG="f", LABEL="mujer", ARM_OPEN=6.0, HEEL_HALF=0.0, PIVOT="ankle"),
)


def main(args):
    if "mvsf" in args:
        side_by_side()
        return
    if "medir" in args:             # medir <blend>: speeds and arm twist of a saved version
        rig, clips = bases_from_blend(args[args.index("medir") + 1])
        for pb in rig.pose.bones:
            pb.rotation_mode = "QUATERNION"
        bn = rig.data.bones
        for sd in ("Left", "Right"):
            R[sd] = dict(fdir=(bn[sd + "MiddleProximal"].head_local - bn[sd + "Hand"].head_local).normalized(),
                         fa_axis=(bn[sd + "Hand"].head_local - bn[sd + "LowerArm"].head_local).normalized())
        motion_report(rig, clips)
        return
    sx = next(a for a in args if a in SEX)
    for k, v in SEX[sx].items():
        setattr(w, k, v)
    R["arm_open"] = w.ARM_OPEN
    w.OUT = os.path.join(ANIM, "sentarse_" + sx)
    os.makedirs(w.OUT, exist_ok=True)
    path = os.path.join(ap.OUT, w.KIT + ".blend")
    print("kit:", path, "saved", time.ctime(os.path.getmtime(path)))
    bpy.ops.wm.open_mainfile(filepath=path)
    ob = bpy.data.objects
    for o in list(ob):
        if o.type == "MESH" and o.hide_render:
            bpy.data.objects.remove(o)
    body, rig = ob[w.BODY], ob[w.BODY + "_rig"]
    w.BODY_OB = body
    BODY_RIG[0] = rig
    skirt = ob[w.SKIRT]
    boot = next(o for o in ob if o.type == "MESH" and o.name.startswith(w.BOOT))
    for pb in rig.pose.bones:
        pb.rotation_mode = "QUATERNION"
    if w.HEELS:
        fl.TACON_JSON = os.path.join(w.OUT, "tacon_medido.json")
        fl.heel_lift(body, rig)
    capture(rig, boot)
    for s, sd, _ in SD:
        R[sd]["ho"] = deg_eul(R[sd]["hand_now"] @ R[sd]["hand_rest"].inverted())
    cloth = sx == "f"
    objs = [body] + [o for o in ob if o.type == "MESH" and o not in (body, skirt)] + ([] if cloth else [skirt])
    mesh = Mesh(objs, skirt if cloth else None)
    MESH[0] = mesh
    # the standing descriptor must give the captured pose back
    pose(rig, Track([(1, stand())]).at(1))
    print("standing check: %.3f deg, %.2f mm" % seam(bases_of(rig), R["basis"]))
    w.set_bases(rig, R["basis"])
    for sd in ("Left", "Right"):
        print("  standing %s arm: supination %.0f, wrist twist %.0f, flex %.0f, ulnar %.0f" % (
            sd, *arm_angles(sd, *(dev(rig.pose.bones[sd + n]) for n in ("UpperArm", "LowerArm", "Hand")))))
    if "armtest" in args:           # the arm measure against known poses (elbow at the side, forearm ahead)
        st = stand()
        sh = rig.pose.bones["RightUpperArm"].head
        for lab, fing, palm in (("palm down", (0, -1, 0), (0, 0, -1)), ("thumb up (palm in)", (0, -1, 0), (-1, 0, 0)),
                                ("palm up", (0, -1, 0), (0, 0, 1))):
            d = dict(st, hp_R=tuple(sh + V(-0.02, -0.27, -0.26)), ho_R=hand_eul("Right", fing, palm),
                     ep_R=(0, 0.3, -1), hs_R=0.0)
            pose(rig, Track([(1, d)]).at(1))
            print("armtest right, elbow down, forearm ahead, %s: supination %.0f, wrist twist %.0f, flex %.0f, "
                  "ulnar %.0f; swivel %.0f" % (lab, *arm_angles("Right", *(dev(rig.pose.bones["Right" + n])
                                                for n in ("UpperArm", "LowerArm", "Hand"))), SWIVEL.get("Right", 0.0)))
        return
    fb = lambda sd: (lambda: foot_bone_pts(rig, sd))  # noqa: E731
    if sx == "m":
        calibrate_male(rig, mesh)
        S, down, up = keys_male()
        IDLE.update(support=1.0, free="R", look=9.0, foot="L")
        contacts = {
            "SitDown": {"pie_der": (fb("Right"), 1, 88), "mano_izq": (mesh.part("hand_L"), 57, 88),
                        "pie_izq": (fb("Left"), 24, 64), "pierna_izq": (mesh.leg_part("Left"), 78, 88),
                        "asiento": (mesh.part("seat"), 60, 88)},
            "SitIdle": {"pie_der": (fb("Right"), 1, LOOP), "mano_izq": (mesh.part("hand_L"), 1, LOOP),
                        "pierna_izq": (mesh.leg_part("Left"), 1, LOOP),
                        "asiento": (mesh.part("seat"), 1, LOOP)},
            "StandUp": {"pie_der": (fb("Right"), 1, 72), "mano_izq": (mesh.part("hand_L"), 1, 26),

                        "pie_izq": (fb("Left"), 26, 64), "suela_der_piel": (mesh.part("foot_R"), 26, 64)},
        }
    else:
        lp = mesh.leg_part
        if FEM_POSE[0] == "seiza":
            calibrate_seiza(rig, mesh)
            S, down, up = keys_female()
            if "pose" in args:          # the seated pose alone, for the author before the clips
                pose(rig, Track([(1, S)]).at(1))
                b0 = bases_of(rig)
                sit = lambda: fl.drive_sit_keys(rig, [skirt])  # noqa: E731
                skirt.hide_render = True
                views = [("frente", -10, V(0, 0.5, 0.45), 1.3), ("perfil", -90, V(0, 0.5, 0.45), 1.3),
                         ("tres_cuartos", -40, V(0, 0.5, 0.45), 1.3), ("atras_34", -150, V(0, 0.5, 0.45), 1.3)]
                closeups(rig, [(b0, sit)], [1], "seiza_sin_falda", views)
                skirt.hide_render = False
                closeups(rig, [(b0, sit)], [1], "seiza_falda_huesos", views[:2])
                return
            IDLE.update(support=0.0, free="L", look=7.0)
            n_dn, n_up = down[-1][0], max(f for f, _ in up)
            contacts = {
                "SitDown": {"pie_izq": (fb("Left"), 1, 44), "rodilla_der": (mesh.part("knee_R"), 44, n_dn),
                            "rodilla_izq": (mesh.part("knee_L"), 66, n_dn), "pierna_der": (lp("Right"), 44, n_dn),
                            "pierna_izq": (lp("Left"), 66, n_dn), "asiento": (mesh.part("seat"), 90, n_dn)},
                "SitIdle": {"rodilla_der": (mesh.part("knee_R"), 1, LOOP), "rodilla_izq": (mesh.part("knee_L"), 1, LOOP),
                            "pierna_der": (lp("Right"), 1, LOOP), "pierna_izq": (lp("Left"), 1, LOOP),
                            "asiento": (mesh.part("seat"), 1, LOOP)},
                "StandUp": {"rodilla_der": (mesh.part("knee_R"), 1, 56), "rodilla_izq": (mesh.part("knee_L"), 1, 28),
                            "pierna_der": (lp("Right"), 1, 26), "pie_izq": (fb("Left"), 52, n_up)},
            }
    if sx == "f" and FEM_POSE[0] != "seiza":
        calibrate_female(rig, mesh)
        S, down, up = keys_female()
        IDLE.update(support=-1.0, free="L", look=7.0)
        contacts = {
            "SitDown": {"pie_izq": (fb("Left"), 1, 46), "rodilla_der_arrodillada": (mesh.part("knee_R"), 46, 70),
                        "pierna_der_arrodillada": (lp("Right"), 46, 70), "rodilla_der": (mesh.part("knee_R"), 94, 106),
                        "rodilla_izq": (mesh.part("knee_L"), 94, 106), "pierna_der": (lp("Right"), 94, 106),
                        "pierna_izq": (lp("Left"), 94, 106), "mano_der": (mesh.part("hand_R"), 94, 106),
                        "asiento": (mesh.part("seat"), 94, 106), "muslo_der": (mesh.part("thigh_R"), 94, 106)},
            "SitIdle": {"rodilla_der": (mesh.part("knee_R"), 1, LOOP), "rodilla_izq": (mesh.part("knee_L"), 1, LOOP),
                        "pierna_der": (lp("Right"), 1, LOOP), "pierna_izq": (lp("Left"), 1, LOOP),
                        "mano_der": (mesh.part("hand_R"), 1, LOOP), "asiento": (mesh.part("seat"), 1, LOOP),
                        "muslo_der": (mesh.part("thigh_R"), 1, LOOP)},
            "StandUp": {"mano_der": (mesh.part("hand_R"), 1, 14), "rodilla_der_arrodillada": (mesh.part("knee_R"), 32, 62),
                        "rodilla_izq_arrodillada": (mesh.part("knee_L"), 32, 34), "pie_izq": (fb("Left"), 58, 98)},
        }
    STATS.update(arm=0.0, leg=0.0, pin=0.0)
    if "probe" in args:              # SitDown only: knees and feet per frame, nothing else
        bs = build(rig, Track(down), Track(down).N, "SitDown")
        P = rig.pose.bones
        for f in range(30, 72, 2):
            w.set_bases(rig, bs[f - 1])
            print("probe %d hip %s L knee %s L foot %s" % (f, *(tuple(round(x, 2) for x in P[n].head) for n in (
                "LeftUpperLeg", "LeftLowerLeg", "LeftFoot"))))
        return
    t0 = time.time()
    tdown, tup = Track(down), Track(up)
    tup.localize(rig)                   # before the chain: localize poses keys with the global swivel search
    SWIVEL_PREV.clear()
    clips = dict(SitDown=build(rig, tdown, tdown.N, "SitDown"))
    clips["SitIdle"] = build(rig, idle_track(S), LOOP, "SitIdle")
    idle_end = dict(SWIVEL_PREV)
    clips["SitIdle"] = build(rig, idle_track(S), LOOP, "SitIdle")     # again from its own end: the loop closes
    SWIVEL_PREV.clear()
    SWIVEL_PREV.update(idle_end)
    clips["StandUp"] = build(rig, tup, tup.N, "StandUp")
    print("built in %.0f s; IK misses: arm %.1f mm, leg %.1f mm; knee pin %.1f mm" % (
        time.time() - t0, STATS["arm"] * 1000, STATS["leg"] * 1000, STATS["pin"] * 1000))
    print("seams: SitDown end -> idle %.4f deg %.3f mm; idle -> StandUp start %.4f deg %.3f mm; idle end -> "
          "start %.3f deg" % (*seam(clips["SitDown"][-1], clips["SitIdle"][0]),
                              *seam(clips["SitIdle"][0], clips["StandUp"][0]),
                              seam(clips["SitIdle"][-1], clips["SitIdle"][0])[0]))
    report(rig, mesh, clips, contacts)
    motion_report(rig, clips)
    hand_floor = "L" if sx == "m" else "R"
    finger_heights(rig, mesh, hand_floor, clips["SitIdle"], [1, LOOP // 2])
    w.LEG_CHECK_Z = R["Left"]["hip"].z * 0.5 + 0.2
    legs = [body, boot] + [o for o in ob if o.type == "MESH" and o.name.startswith(w.KNEES)]
    for nm in ("SitDown", "SitIdle", "StandUp"):
        leg_gaps(rig, legs, clips[nm][::3], nm + " every 3rd frame")
        limb_gap(rig, mesh, clips[nm], nm, step=2 if nm != "SitIdle" else 15)
        leg_pen(rig, mesh, clips[nm], nm, step=3 if nm != "SitIdle" else 30)
    acts = [key_clip(rig, clips["SitDown"], "AN_humano_%s_SitDown" % sx),
            key_clip(rig, clips["SitIdle"], "AN_humano_%s_SitIdle" % sx, loop=True),
            key_clip(rig, clips["StandUp"], "AN_humano_%s_StandUp" % sx)]
    rig.animation_data.action = acts[1]
    bpy.context.scene.render.fps = FPS
    print("loop_check:", w.loop_check.run(object=rig.name, action=acts[1].name, frames=[1, LOOP + 1]))
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(w.OUT, "sentarse_%s.blend" % sx), copy=True)
    rig.animation_data_clear()
    nothing = lambda: None  # noqa: E731
    seq = ([(b, nothing, None, "baja") for b in clips["SitDown"]] +
           [(b, nothing, None, "sentado") for b in clips["SitIdle"] * 2] +
           [(b, nothing, None, "se levanta") for b in clips["StandUp"]])
    if "cerca" in args and sx == "m":
        marks = [1, 10, 17, 24, 38, 44, 48, 53, 57, 60, 70, 88]
        closeups(rig, [(b, nothing) for b in clips["SitDown"]], marks, "baja",
                 [("perfil", -90, V(0, 0.3, 0.85), 2.0), ("tres_cuartos", -40, V(0, 0.3, 0.85), 2.0)])
        S0 = [(b, nothing) for b in clips["SitIdle"]]
        closeups(rig, S0, [1, 45, 90, 135], "sentado",
                 [("mano_suelo", -60, CAL["palm_L"] + V(0, 0, 0.05), 0.45),
                  ("antebrazo_rodilla", -150, CAL["palm_R"] + V(0.05, 0.1, 0.0), 0.6),
                  ("antebrazo_frente", 20, CAL["palm_R"] + V(0.05, 0.1, 0.0), 0.6),
                  ("pies", -90, V(0, 0.2, 0.1), 1.0), ("asiento", -90, V(0, 0.62, 0.12), 0.6)])
        closeups(rig, [(b, nothing) for b in clips["SitDown"]], [36, 40, 43, 46, 50, 88], "rodilla_der",
                 [("fuera", 90, "RightLowerLeg", 0.5), ("frente", -20, "RightLowerLeg", 0.5)])
        closeups(rig, S0, [1], "pose_final", [("derecha", 90, V(0, 0.4, 0.5), 1.3), ("frente", -10, V(0, 0.4, 0.5), 1.3),
                                             ("arriba_34", -130, V(0, 0.4, 0.5), 1.3)])
        closeups(rig, [(b, nothing) for b in clips["StandUp"]], [42, 45, 48, 51, 54, 57], "rodilla_izq_sube",
                 [("fuera", -90, "LeftLowerLeg", 0.6), ("frente", 20, "LeftLowerLeg", 0.6)])
        closeups(rig, [(b, nothing) for b in clips["StandUp"]], [1, 10, 17, 26, 32, 42, 54, 64, 72], "sube",
                 [("perfil", -90, V(0, 0.3, 0.85), 2.0), ("tres_cuartos", -40, V(0, 0.3, 0.85), 2.0)])
    if "cerca" in args and sx == "f":
        sit = lambda: fl.drive_sit_keys(rig, [skirt])  # noqa: E731
        nd, nu = len(clips["SitDown"]), len(clips["StandUp"])
        marks = [1, 12, 22, 32, 40, 46, 56, 63, 70, 78, 84, 90, 96, nd] if FEM_POSE[0] == "seiza" else             [1, 12, 20, 30, 38, 46, 56, 63, 70, 80, 88, 94, 106]
        closeups(rig, [(b, sit) for b in clips["SitDown"]], marks, "baja",
                 [("perfil", -90, V(0, 0.3, 0.85), 2.0), ("tres_cuartos", -40, V(0, 0.3, 0.85), 2.0)])
        S0 = [(b, sit) for b in clips["SitIdle"]]
        skirt.hide_render = True
        closeups(rig, S0, [1], "pose_sin_falda", [("frente", -10, V(0, 0.4, 0.4), 1.4), ("izquierda", -90, V(0, 0.4, 0.4), 1.4),
                                                   ("derecha", 90, V(0, 0.4, 0.4), 1.4), ("arriba_34", -130, V(0, 0.4, 0.4), 1.4)])
        closeups(rig, [(b, sit) for b in clips["SitDown"]], [46, 50, 53, 56, 60, 63, 66, 70, 80, 88], "rodillas",
                 [("izquierda", -90, V(0, 0.3, 0.2), 1.0), ("frente", -20, V(0, 0.3, 0.2), 1.0)])
        closeups(rig, S0, [1, 90], "manos", [("mano_suelo", 60, CAL["palm_R"] + V(0, 0, 0.05), 0.45),
                                             ("regazo", -30, CAL["lap_L"], 0.5)])
        skirt.hide_render = False
        closeups(rig, S0, [1], "pose_falda_huesos", [("frente", -10, V(0, 0.4, 0.4), 1.4), ("izquierda", -90, V(0, 0.4, 0.4), 1.4)])
        up_marks = [1, 8, 16, 22, 26, 32, 40, 46, 52, 60, 70, 80, nu] if FEM_POSE[0] == "seiza" else             [1, 10, 20, 32, 46, 56, 62, 70, 78, 86, 96]
        closeups(rig, [(b, sit) for b in clips["StandUp"]], up_marks, "sube",
                 [("perfil", -90, V(0, 0.3, 0.85), 2.0), ("tres_cuartos", -40, V(0, 0.3, 0.85), 2.0)])
    if "video" in args and (sx == "m" or "nosim" in args):
        # without cloth the skirt is hidden: Unity simulates it, and skinned with the Sit keys it goes under the floor
        skirt.hide_render = sx == "f"
        panels = [[("3/4", -50, False), ("perfil", -90, False)], [("frente", 0, False), ("3/4 de atrás", -150, False)]]
        video(rig, seq, panels, resume="resume" in args)
    if sx == "f" and "nosim" not in args:
        sit = lambda: fl.drive_sit_keys(rig, [skirt])  # noqa: E731
        sims = sim_seq(body, rig, skirt, [b for b, _, _, _ in seq])
        skirt_report(rig, mesh, skirt, seq, sims, sit)
        if "video" in args:
            st = rr.sim_obj(skirt, rig)
            seq = [(b, sit, sims[i], lab) for i, (b, _, _, lab) in enumerate(seq)]
            panels = [[("3/4, tela sobre huesos", -50, False), ("3/4, tela simulada", -50, True)],
                      [("perfil, tela sobre huesos", -90, False), ("perfil, tela simulada", -90, True)]]
            video(rig, seq, panels, skirt, st, resume="resume" in args)
    if "export" in args:
        export_clips(rig, acts)


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
