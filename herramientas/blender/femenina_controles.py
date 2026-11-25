"""Single-purpose creator keys for the female body (humano_f): the controls behind "Joven <-> Madura".

    blender --background --factory-startup --python femenina_controles.py -- [build] [extremos]

Design: docs/borradores/creador_madurez_y_libertad.md. There is no separate "mature" body: every trait that
changes between a young and a mature woman is a plain creator control, each one a shape key (same mesh, same
skeleton, same UV) with a hard cap on its displacement. "Madurez" is a PRESET of those controls (preset table in
controles_f.json), never a model of its own.

Keys (value 0..1 at the cap; the creator maps a 0..100 slider, 50 = base, to a minus and a plus key):
  eyes    Eyelid_Heavy / Eyelid_Wide   Eyes_Long / Eyes_Short   Eyes_Tall / Eyes_Flat   Eyes_Tilt_Down / Eyes_Tilt_Up
          Eyes_Apart / Eyes_Close      Eyes_High / Eyes_Low
  brows   Brows_Low / Brows_High
  face    Face_Long / Face_Short       Cheeks_Wide / Cheeks_Narrow   Chin_Wide / Chin_Pointed   Jaw_Angle
  mouth   Mouth_Wide / Mouth_Narrow    Mouth_High / Mouth_Low        Lips_Full / Lips_Thin
  nose    Nose_Long / Nose_Short       Nose_High / Nose_Low
  ears    Ears_Big / Ears_Small
  body    Hips_Wide and Thighs_Thick are REBUILT here (hips: a taper that does not pinch the waist; thighs: fullest
          at the upper third, little on the inner side). The old keys of personajes_vroid.py stay until this is ported there.
`build` adds them to salida/Personajes/humano_f.blend (read only) -> salida/madura/humano_f_controles.blend/.fbx
and writes salida/madura/controles_f.json (slider id -> keys, max displacement in mm, the Madurez preset).
`extremos` renders every control alone at both ends and a few worst-case combinations (docs/galeria/personajes/
controles_extremos.png) and prints the displacement budget per zone.
"""
import json
import math
import os
import sys

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)

import bpy  # noqa: E402
import numpy as np  # noqa: E402

import armadura_pesada as ap  # noqa: E402
import femenina_madura as fm  # noqa: E402  (HIPS, THIGHS numbers, stage, tile helpers)
import personajes_galeria as pg  # noqa: E402
import personajes_vroid as pv  # noqa: E402

OUT = fm.OUT
SEX, H, SFX = "f", 1.70, ""
BLEND = os.path.join(OUT, "humano_f_controles.blend")
FBX = os.path.join(OUT, "humano_f_controles.fbx")
JSON = os.path.join(OUT, "controles_f.json")


def configure(sex):
    """The same controls for the male body (humano_m, 1.80 m): `-- m build ...`; sheets and files get a _m suffix."""
    global SEX, H, SFX, BLEND, FBX, JSON, PRESET
    SEX, H, SFX = sex, pv.SEXES[sex]["height"], "" if sex == "f" else "_m"
    BLEND = os.path.join(OUT, "humano_%s_controles.blend" % sex)
    FBX = os.path.join(OUT, "humano_%s_controles.fbx" % sex)
    JSON = os.path.join(OUT, "controles_%s.json" % sex)
    PRESET = PRESET_MADURA if sex == "f" else PRESET_MADURO
smooth, gauss = fm.smooth, fm.gauss

# ------------------------------------------------------------------ caps (value 1 of each key; m or fraction)
AMP = dict(
    eye_long=0.20, eye_short=-0.15,         # x scale of the eye about its centre
    eye_tall=0.15, eye_flat=-0.30,          # z scale
    eye_tilt=0.35,                          # corner rise as a share of the offset from the eye centre
    eye_apart=0.008, eye_close=-0.006,      # m, translation of each eye outward / inward
    eye_high=0.004, eye_low=-0.004,         # m
    lid_heavy={"Blink": 0.30}, lid_wide={"Fcl_EYE_Spread": 0.5},
    brow=0.007,                             # m up / down
    face_long=0.010, face_short=-0.006,     # m, lower face (chin drop)
    cheeks=0.12,                            # x scale of the cheek band (+ wide, - narrow)
    chin_wide=0.005, chin_pointed=-0.004,   # m, sideways at the chin tip
    jaw_angle=0.0055,                       # m, jaw corner out
    mouth_w=0.30, mouth_h=0.006,            # x scale about the mouth centre; m up / down
    lips_full=dict(z=0.35, x=0.06), lips_thin=dict(z=-0.35, x=-0.05),
    nose_len=0.010, nose_short=-0.006,      # m, forward / back
    nose_high=0.006, nose_low=-0.006,       # m, up / down
    ears_big=0.16, ears_small=-0.15,        # scale about the ear centre
)

METRIC = {"eye_apart", "eye_close", "eye_high", "eye_low", "brow", "face_long", "face_short", "chin_wide",
          "chin_pointed", "jaw_angle", "mouth_h", "nose_len", "nose_short", "nose_high", "nose_low"}   # metres: scaled by the height

# slider id -> (minus key, plus key); 0..100, 50 = base (HumanBody.ApplyPair)
SLIDERS = {
    "eyelid": ("Eyelid_Wide", "Eyelid_Heavy"), "eye_length": ("Eyes_Short", "Eyes_Long"),
    "eye_height": ("Eyes_Flat", "Eyes_Tall"), "eye_tilt": ("Eyes_Tilt_Down", "Eyes_Tilt_Up"),
    "eye_spacing": ("Eyes_Close", "Eyes_Apart"), "eye_position": ("Eyes_Low", "Eyes_High"),
    "brow_height": ("Brows_Low", "Brows_High"), "face_long": ("Face_Short", "Face_Long"),
    "cheekbones": ("Cheeks_Narrow", "Cheeks_Wide"), "chin_shape": ("Chin_Pointed", "Chin_Wide"),
    "jaw_angle": (None, "Jaw_Angle"), "mouth_width": ("Mouth_Narrow", "Mouth_Wide"),
    "mouth_height": ("Mouth_Low", "Mouth_High"), "lips_full": ("Lips_Thin", "Lips_Full"),
    "nose_length": ("Nose_Short", "Nose_Long"), "nose_height": ("Nose_Low", "Nose_High"),
    "ear_size": ("Ears_Small", "Ears_Big"),
}
# Madurez 100 %: slider values (0..100; 50 = unchanged) and the existing controls it also moves. Tuned on the sheets.
PRESET_MADURA = {
    "eyelid": 74, "eye_length": 58, "eye_height": 40, "eye_tilt": 50, "eye_spacing": 50, "eye_position": 50,
    "brow_height": 28, "face_long": 62, "cheekbones": 36, "chin_shape": 62, "jaw_angle": 60,
    "mouth_width": 50, "mouth_height": 50, "lips_full": 60, "nose_length": 50, "nose_height": 50, "ear_size": 50,
    "hips": 100, "glutes": 76, "thighs": 78, "belly": 60, "waist": 50,
}


# Mature man: the same bars, other values (heavier lid, lower brows, a firmer jaw and a squarer chin, a longer face,
# a little weight at the waist). Tuned on the sheets; the body bars only use keys that already exist for the man.
PRESET_MADURO = {
    "eyelid": 66, "eye_length": 54, "eye_height": 44, "eye_tilt": 50, "eye_spacing": 50, "eye_position": 50,
    "brow_height": 36, "face_long": 60, "cheekbones": 44, "chin_shape": 66, "jaw_angle": 72,
    "mouth_width": 50, "mouth_height": 50, "lips_full": 46, "nose_length": 56, "nose_height": 50, "ear_size": 50,
    "belly": 56, "waist": 56, "weight": 58,
}
PRESET = PRESET_MADURA


def basis_context(obj, arm):
    """Positions, weights, landmarks shared by every key."""
    P, F, marks = pv.fields(obj, arm, SEX, H)
    me = obj.data
    gi = {g.name: g.index for g in obj.vertex_groups}
    W = np.zeros((len(P), len(gi)))
    for v in me.vertices:
        for g in v.groups:
            W[v.index, g.group] = g.weight
    mats = [m.name for m in me.materials]
    fidx = np.zeros(len(P), int)
    for poly in me.polygons:
        fidx[list(poly.vertices)] = poly.material_index

    def w(*names):
        return sum(W[:, gi[n]] for n in names if n in gi)

    def verts_of(tag):
        return np.isin(fidx, [i for i, n in enumerate(mats) if tag in n])

    return dict(P=P, F=F, marks=marks, me=me, w=w, verts_of=verts_of, arm=arm)


def eye_geometry(C):
    P, w, verts_of = C["P"], C["w"], C["verts_of"]
    x, y, z = P.T
    head = np.clip(w("Head", "LeftEye", "RightEye"), 0, 1)
    white = verts_of("EyeWhite")
    cx, cz, cy = np.zeros(len(P)), np.zeros(len(P)), np.zeros(len(P))
    f = np.zeros(len(P))
    r = None
    for sgn in (1, -1):
        e = P[white & (x * sgn > 0)]
        c = e.mean(0)
        r = np.ptp(e[:, 0]) / 2
        side = x * sgn > 0
        cx[side], cz[side], cy[side] = c[0], c[2], c[1]
        d = np.hypot(x - c[0], z - c[2])
        fe = head * (1 - smooth((d - r) / (0.9 * r))) * (y < c[1] + 0.01) * side
        f = np.maximum(f, fe)
    return dict(cx=cx, cz=cz, f=f, r=r)


def controls_displacements(obj, arm):
    C = basis_context(obj, arm)
    P, F, marks, w, verts_of = C["P"], C["F"], C["marks"], C["w"], C["verts_of"]
    x, y, z = P.T
    zero = 0 * x
    sgn = np.sign(x)
    D = {}
    G = eye_geometry(C)
    f, ex, ez = G["f"], x - G["cx"], z - G["cz"]
    out_x = sgn * ex                                    # + toward the outer corner
    k = H / 1.70
    a = {n: (v * k if isinstance(v, float) and n in METRIC else v) for n, v in AMP.items()}
    a["lips_full"], a["lips_thin"] = AMP["lips_full"], AMP["lips_thin"]
    D["Eyes_Long"] = np.stack([a["eye_long"] * ex * f, zero, zero], 1)
    D["Eyes_Short"] = np.stack([a["eye_short"] * ex * f, zero, zero], 1)
    D["Eyes_Tall"] = np.stack([zero, zero, a["eye_tall"] * ez * f], 1)
    D["Eyes_Flat"] = np.stack([zero, zero, a["eye_flat"] * ez * f], 1)
    D["Eyes_Tilt_Up"] = np.stack([zero, zero, a["eye_tilt"] * out_x * f], 1)
    D["Eyes_Tilt_Down"] = np.stack([zero, zero, -a["eye_tilt"] * out_x * f], 1)
    D["Eyes_Apart"] = np.stack([sgn * a["eye_apart"] * f, zero, zero], 1)
    D["Eyes_Close"] = np.stack([sgn * a["eye_close"] * f, zero, zero], 1)
    D["Eyes_High"] = np.stack([zero, zero, a["eye_high"] * f], 1)
    D["Eyes_Low"] = np.stack([zero, zero, a["eye_low"] * f], 1)
    kb = C["me"].shape_keys.key_blocks

    def baked(spec):
        d = np.zeros_like(P)
        for kname, amount in spec.items():
            co = np.empty(len(P) * 3)
            kb[kname].data.foreach_get("co", co)
            d += amount * (co.reshape(-1, 3) - P)
        return d

    D["Eyelid_Heavy"] = baked(a["lid_heavy"])
    D["Eyelid_Wide"] = baked(a["lid_wide"])
    # brows
    br = verts_of("FaceBrow")
    D["Brows_Low"] = np.stack([zero, zero, np.where(br, -a["brow"], 0.0)], 1)
    D["Brows_High"] = np.stack([zero, zero, np.where(br, a["brow"], 0.0)], 1)
    # face masks (the ears must not follow the cheeks and jaw)
    head = np.clip(w("Head", "LeftEye", "RightEye"), 0, 1)
    ear = smooth((np.abs(x) - 0.080) / 0.020) * smooth((y + 0.01) / 0.03)
    keep = 1 - ear
    fwd = np.clip((0.045 - y) / 0.09, 0, 1)
    eye_z, chin_z, mouth_z = marks["eye_z"], marks["chin_z"], marks["mouth_z"]
    lower = head * fwd * smooth((eye_z - z) / (eye_z - chin_z)) * keep
    D["Face_Long"] = np.stack([zero, zero, -a["face_long"] * lower], 1)
    D["Face_Short"] = np.stack([zero, zero, -a["face_short"] * lower], 1)
    band = F["cheeks"] * keep[:, None]
    D["Cheeks_Wide"] = a["cheeks"] * band
    D["Cheeks_Narrow"] = -a["cheeks"] * band
    tip = head * fwd * gauss(z, chin_z + 0.010, 0.013) * smooth(np.abs(x) / 0.008) * gauss(np.abs(x), 0.022, 0.016)
    D["Chin_Wide"] = np.stack([sgn * a["chin_wide"] * tip, zero, zero], 1)
    D["Chin_Pointed"] = np.stack([sgn * a["chin_pointed"] * tip, zero, zero], 1)
    jz = chin_z + 0.45 * (mouth_z - chin_z)
    D["Jaw_Angle"] = np.stack([sgn * a["jaw_angle"] * head * fwd * gauss(z, jz, 0.014)
                               * smooth((np.abs(x) - 0.012) / 0.02) * keep, zero, zero], 1)
    # mouth
    mm = verts_of("FaceMouth")
    mc = P[mm].mean(0)
    mx, mz = np.where(mm, x - mc[0], 0.0), np.where(mm, z - mc[2], 0.0)
    D["Mouth_Wide"] = np.stack([a["mouth_w"] * mx, zero, zero], 1)
    D["Mouth_Narrow"] = np.stack([-0.75 * a["mouth_w"] * mx, zero, zero], 1)
    D["Mouth_High"] = np.stack([zero, zero, np.where(mm, a["mouth_h"], 0.0)], 1)
    D["Mouth_Low"] = np.stack([zero, zero, np.where(mm, -a["mouth_h"], 0.0)], 1)
    D["Lips_Full"] = np.stack([a["lips_full"]["x"] * mx, zero, a["lips_full"]["z"] * mz], 1)
    D["Lips_Thin"] = np.stack([a["lips_thin"]["x"] * mx, zero, a["lips_thin"]["z"] * mz], 1)
    # nose: the creator's own mask (personajes_vroid.fields), as a vertical / forward move
    mid = verts_of("Face_00_SKIN") & (np.abs(x) < 0.004)
    nzm = mid & (z > mouth_z + 0.005) & (z < eye_z)
    nose = P[nzm][np.argmin(y[nzm])]
    nc = nose + np.array([0, 0.006, 0.004]) * H / 1.7
    R = 0.8 * (nose[2] - mouth_z)
    nz = head * (1 - smooth((np.linalg.norm(P - nc, axis=1) - 0.5 * R) / (0.5 * R)))
    D["Nose_Long"] = np.stack([zero, -a["nose_len"] * nz, zero], 1)
    D["Nose_Short"] = np.stack([zero, -a["nose_short"] * nz, zero], 1)
    D["Nose_High"] = np.stack([zero, zero, a["nose_high"] * nz], 1)
    D["Nose_Low"] = np.stack([zero, zero, a["nose_low"] * nz], 1)
    # ears: scale about each ear centre
    e = np.zeros_like(P)
    for sg in (1, -1):
        m = (ear > 0.5) & (head > 0.5) & (sgn == sg)
        if m.any():
            e[sgn == sg] = (P - P[m].mean(0))[sgn == sg] * (ear * head)[sgn == sg, None]   # smooth edge: no tearing
    D["Ears_Big"] = a["ears_big"] * e
    D["Ears_Small"] = a["ears_small"] * e
    if SEX == "f":
        # body: hips (taper that does not pinch the waist) and thighs (fullest at the upper third)
        Pm, Dm, _ = fm.mature_displacements(obj, arm)
        hips_only = fm.HIPS["x"]
        saved = dict(fm.HIPS)
        fm.HIPS.update(glutes=0.0, waist=0.0, belly=0.0)
        try:
            _, Dh, _ = fm.mature_displacements(obj, arm)
        finally:
            fm.HIPS.clear()
            fm.HIPS.update(saved)
        D["Hips_Wide"] = Dh["Madura_Cadera"]
        D["Thighs_Thick"] = Dm["Madura_Muslos"] * (0.22 / fm.THIGHS["r"])
    return P, D, marks


def add_keys(obj, arm):
    P, D, marks = controls_displacements(obj, arm)
    kbs = obj.data.shape_keys.key_blocks
    report = {}
    for name, d in D.items():
        co = (P + d).ravel()
        if name in kbs:                         # rebuilt keys: same name, new shape
            kb = kbs[name]
            kb.data.foreach_set("co", co)
        else:
            kb = obj.shape_key_add(name=name, from_mix=False)
            kb.data.foreach_set("co", co)
        kb.value = 0.0
        mag = np.linalg.norm(d, axis=1)
        left, right = mag[P[:, 0] > 0.001].sum(), mag[P[:, 0] < -0.001].sum()
        assert abs(left - right) <= 0.08 * max(left, right) + 1e-6, (name, left, right)
        report[name] = round(float(mag.max() * 1000), 2)
    return report


def build():
    os.makedirs(OUT, exist_ok=True)
    bpy.ops.wm.open_mainfile(filepath=os.path.join(pv.OUT, "humano_%s.blend" % SEX))
    obj, arm = bpy.data.objects["humano_" + SEX], bpy.data.objects["humano_%s_rig" % SEX]
    for o in bpy.data.objects:
        o.select_set(False)
    report = add_keys(obj, arm)
    print("@@ max displacement (mm):", report)
    keys = [k.name for k in obj.data.shape_keys.key_blocks]
    table = dict(sliders={k: dict(minus=v[0], plus=v[1]) for k, v in SLIDERS.items()},
                 max_mm=report, madurez=PRESET,
                 note="slider 0..100, 50 = base; minus key below 50, plus key above (HumanBody.ApplyPair)")
    with open(JSON, "w", encoding="utf-8") as f:
        json.dump(table, f, indent=1, ensure_ascii=False)
    bpy.context.preferences.filepaths.save_version = 0
    bpy.ops.wm.save_as_mainfile(filepath=BLEND)
    head_z = arm.data.bones["Head"].head_local.z
    bpy.context.view_layer.objects.active = arm
    arm.select_set(True)
    pv.export(obj, arm, FBX)
    print("@@ check:", pv.verify(FBX, SEX, H, keys, "humano_%s_piel" % SEX, head_z))


GROUPS = {
    "ojos": ("eyelid", "eye_length", "eye_height", "eye_tilt"),
    "ojos2": ("eye_spacing", "eye_position", "brow_height", "face_long"),
    "cara": ("cheekbones", "chin_shape", "jaw_angle", "mouth_width"),
    "boca": ("mouth_height", "lips_full", "nose_length", "nose_height", "ear_size"),
}


def set_values(body, vals):
    kbs = body.data.shape_keys.key_blocks
    for k in kbs:
        if k.name != "Basis":
            k.value = 0.0
    for n, v in vals.items():
        kbs[n].value = v
    bpy.context.view_layer.update()


EXISTING = {"hips": ("Hips_Narrow", "Hips_Wide"), "glutes": ("Glutes_Flat", "Glutes_Big"),
            "thighs": ("Thighs_Thin", "Thighs_Thick"), "belly": (None, "Belly_Big"),
            "waist": ("Waist_Narrow", "Waist_Wide"), "weight": ("Weight_Thin", "Weight_Heavy")}


def slider_values(sliders):
    """{slider id: 0..100} -> {key: weight} like HumanBody.ApplyPair."""
    out = {}
    for sid, v in sliders.items():
        lo, hi = SLIDERS[sid] if sid in SLIDERS else EXISTING[sid]
        if lo and v < 50:
            out[lo] = (50 - v) / 50
        if hi and v > 50:
            out[hi] = (v - 50) / 50
    return out


def madurez():
    """Joven, 50 % and 100 % of the Madurez preset (the sliders move along the line from 50 to the preset value)."""
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(OUT, "_tiles_ctl")
    rows = []
    for m in (0.0, 0.5, 1.0):
        vals = slider_values({k: 50 + (v - 50) * m for k, v in PRESET.items()})
        set_values(body, vals)
        lab = "madurez %d%%" % round(m * 100)
        rows.append([
            ap.tile(rig, 0, lab + " cara", os.path.join(tiles, "m_c_%d.png" % (m * 100)), 1.50 * H / 1.70, 0.30 * H / 1.70),
            ap.tile(rig, -35, lab + " cara 3/4", os.path.join(tiles, "m_c3_%d.png" % (m * 100)), 1.50 * H / 1.70, 0.30 * H / 1.70),
            ap.tile(rig, 0, lab + " cuerpo", os.path.join(tiles, "m_b_%d.png" % (m * 100)), 0.86 * H / 1.70, 1.78 * H / 1.70),
            ap.tile(rig, -35, lab + " 3/4", os.path.join(tiles, "m_b3_%d.png" % (m * 100)), 0.86 * H / 1.70, 1.78 * H / 1.70)])
    set_values(body, {})
    pg.stitch(rows, os.path.join(pg.GAL, "controles_madurez%s.png" % SFX))


MUSCULOSO_TEST = {"Muscle_High": 1.0, "Shoulders_Wide": 1.0, "Chest_Big": 1.0, "Arms_Thick": 1.0, "Waist_Narrow": 0.8,
                  "Thighs_Thick": 0.7, "Weight_Heavy": 0.25}


def musculoso_test(values=None):
    """Base vs the existing keys of a strong body at their caps (what the creator reaches today)."""
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(OUT, "_tiles_ctl")
    row = []
    for lab, vals, rz in (("base", {}, 0), ("existentes al maximo", values or MUSCULOSO_TEST, 0),
                          ("existentes al maximo", values or MUSCULOSO_TEST, -35), ("perfil", values or MUSCULOSO_TEST, -90)):
        set_values(body, vals)
        row.append(ap.tile(rig, rz, "%s" % lab, os.path.join(tiles, "mus_%s_%d.png" % (lab[:4], rz)),
                           0.92 * H / 1.70, 1.95 * H / 1.70))
    set_values(body, {})
    pg.stitch([row], os.path.join(pg.GAL, "musculoso_actual_m.png"))


def cuerpo_extremos():
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    pg.pose_arms_down(rig, 1.0)
    tiles = os.path.join(OUT, "_tiles_ctl")
    rows = []
    for sid in ("hips", "thighs", "glutes", "belly"):
        lo, hi = EXISTING[sid]
        row = []
        for lab, vals in (("min", {lo: 1.0} if lo else {}), ("base", {}), ("max", {hi: 1.0})):
            set_values(body, vals)
            row.append(ap.tile(rig, -35 if sid != "glutes" else 150, "%s %s" % (sid, lab),
                               os.path.join(tiles, "b_%s_%s.png" % (sid, lab)), 0.80 * H / 1.70, 0.95 * H / 1.70))
        rows.append(row)
    set_values(body, {})
    pg.stitch(rows, os.path.join(pg.GAL, "controles_cuerpo%s.png" % SFX))


def extremos(only=None):
    """One sheet per group: every control at its minus end, base and plus end (face close-up, front and three quarters
    for the ears and the jaw)."""
    body, rig = fm.stage(BLEND)
    body.hide_render = False
    pg.reset_pose(rig)
    tiles = os.path.join(OUT, "_tiles_ctl")
    os.makedirs(tiles, exist_ok=True)
    for gname, sids in GROUPS.items():
        if only and gname not in only:
            continue
        rows = []
        for sid in sids:
            lo, hi = SLIDERS[sid]
            row = []
            for lab, vals in (("min", {lo: 1.0} if lo else {}), ("base", {}), ("max", {hi: 1.0})):
                set_values(body, vals)
                rz = -35 if sid in ("ear_size", "jaw_angle", "nose_length", "nose_height") else 0
                row.append(ap.tile(rig, rz, "%s %s" % (sid, lab), os.path.join(tiles, "%s_%s.png" % (sid, lab)), 1.50 * H / 1.70, 0.30 * H / 1.70))
            rows.append(row)
        set_values(body, {})
        pg.stitch(rows, os.path.join(pg.GAL, "controles_%s%s.png" % (gname, SFX)))


if __name__ == "__main__":
    args = sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else []
    if "m" in args:
        configure("m")
    if "build" in args or not args:
        build()
    if "musculoso" in args:
        musculoso_test()
    if "madurez" in args:
        madurez()
    if "cuerpo" in args:
        cuerpo_extremos()
    if "extremos" in args:
        extremos([a for a in args if a in GROUPS] or None)
