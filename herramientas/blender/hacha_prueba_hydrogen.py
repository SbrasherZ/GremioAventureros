"""Double-bit battle axe test script (Comun and Rara), reusing armas_kit helpers and 2K materials.

  D:\\Blender\\blender.exe --background --factory-startup --python hacha_prueba_hydrogen.py -- [px=600] [foto=<prefix>]

Frame: Z up along the haft, X across the symmetric blades, Y thickness.
Empties: mano_hacha_<look> (main hand, lower) and mano2_hacha_<look> (upper hand).
"""
import math
import os
import sys

import bmesh
import bpy
import numpy as np
from mathutils.bvhtree import BVHTree

DIR = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, DIR)
import armas_kit as ak  # noqa: E402

HAFT_SEGS = 16


# ------------------------------------------------------------------ parameters

def params(look, seed=1):
    """Design parameters for one battle axe; seed allows procedural variations later."""
    rng = np.random.default_rng(seed)
    rara = look == "rara"
    if rara:
        total_len = 1.45
        eye_h = 0.125
        spike_h = 0.1575          # 30 mm collar + ~130 mm spike rising to 1.450 m
        z_eye = total_len - eye_h / 2 - spike_h
        blade_h = 0.34
        half_w = 0.23
        wood = ak.ROBLE
        metal, edge = ak.ACERO, ak.FILO
        trim, trim_bright = ak.LATON, ak.DORADO
        b_cheek, b_bevel = ak.HOJA, ak.BISEL
        grip_kind = "alambre"
        hand1_z, hand2_z = 0.245, 0.795
        grip_len = 0.165
        cap_kind = "espolon"
        butt_kind = "pomo_gema"
        butt_h = 0.064
        nicks = ()
    else:
        total_len = 1.35
        blade_h = 0.30
        half_w = 0.20
        eye_h = 0.110
        z_eye = total_len - blade_h / 2      # horns sweep to 1.350 m; low octagonal nut sits inside
        spike_h = 0.028
        wood = ak.MADERA
        metal, edge = ak.HIERRO, ak.HIERRO_B
        trim, trim_bright = ak.HIERRO, ak.HIERRO_B
        b_cheek, b_bevel = ak.HOJA_C, ak.BISEL_C
        grip_kind = "liso"
        hand1_z, hand2_z = 0.235, 0.775
        grip_len = 0.165
        cap_kind = "tapa"
        butt_kind = "casquillo"
        butt_h = 0.055
        nicks = tuple(sorted(float(v) for v in rng.uniform(-0.72, 0.72, 3)))

    return dict(
        look=look,
        rara=rara,
        seed=seed,
        total_len=total_len,
        z_eye=z_eye,
        eye_h=eye_h,
        eye_rx=0.0265,
        eye_ry=0.0215,          # bulges ~6.7 mm outside the ~14.8 mm cheek root at the middle
        spike_h=spike_h,
        blade_h=blade_h,
        half_w=half_w,
        bevel_w=0.0155 if rara else 0.0145,
        bevel_t=0.0024,
        edge_t=0.00022,
        neck_x=0.052 if rara else 0.048,
        neck_h=0.040 if rara else 0.042,
        hook=rara,
        groove=rara,
        border=rara,
        ornament="RuneStar" if rara else None,
        nicks=nicks,
        haft_rx=0.0210,
        haft_ry=0.0176,
        butt_rx=0.0235,
        butt_ry=0.0198,
        butt_h=butt_h,
        langet_len=0.170 if rara else 0.145,
        hand1_z=hand1_z,
        hand2_z=hand2_z,
        grip_len=grip_len,
        grip_kind=grip_kind,
        cap_kind=cap_kind,
        butt_kind=butt_kind,
        mats=dict(
            wood=wood, metal=metal, edge=edge, trim=trim, trim_b=trim_bright,
            cheek=b_cheek, bevel=b_bevel,
            cuero=ak.CUERO, cuero_o=ak.CUERO_O, gema=ak.GEMA, alambre=ak.ALAMBRE,
        ),
    )


def _ring_grid(M, c, prof, segs, mats, name, sy=1.0, turn=0.0, cap=False, base=True):
    """Lathe helper around +Z with optional open caps for parts embedded in the haft/eye."""
    c = np.asarray(c, float)
    t = turn + np.arange(segs) / segs * 2.0 * math.pi
    ring = np.stack([np.cos(t), sy * np.sin(t), np.zeros(segs)], axis=1)
    G = [c + r * ring + np.array((0.0, 0.0, h)) for r, h in prof]
    mat_arg = np.asarray(mats)[:, None] if np.ndim(mats) else mats
    M.grid(G, mat_arg, name, closed=True, cap=cap, base=base)


# ------------------------------------------------------------------ haft

def haft_profile(p):
    """Returns rx(z), ry(z) functions along the oval haft with a subtle swell at the butt."""
    L_top = p["z_eye"] + p["eye_h"] * 0.5 + (0.005 if p["rara"] else 0.014)
    z_bot = 0.052 if p["rara"] else 0.036
    rx0, ry0 = p["haft_rx"], p["haft_ry"]
    brx, bry = p["butt_rx"], p["butt_ry"]

    def radii(z):
        z = np.asarray(z, float)
        t_butt = np.clip((0.32 - z) / 0.28, 0.0, 1.0)
        t_butt = t_butt * t_butt * (3.0 - 2.0 * t_butt)
        eye_in = np.exp(-((z - p["z_eye"]) / (p["eye_h"] * 0.65)) ** 2)
        palm = (
            0.0007 * np.exp(-((z - p["hand1_z"]) / 0.08) ** 2)
            + 0.0005 * np.exp(-((z - p["hand2_z"]) / 0.08) ** 2)
        )
        rx = rx0 + (brx - rx0) * t_butt + palm - 0.0008 * eye_in
        ry = ry0 + (bry - ry0) * t_butt + palm * 0.85 - 0.0006 * eye_in
        return rx, ry

    return radii, z_bot, L_top


def haft(M, p):
    """Oval wooden haft (MADERA or ROBLE) running from inside butt cap through eye into top cap/spike."""
    radii, z_bot, z_top = haft_profile(p)
    zs = np.unique(np.concatenate([
        np.linspace(z_bot, 0.34, 6),
        np.linspace(0.34, p["z_eye"] - p["eye_h"] * 0.5, 5),
        np.linspace(p["z_eye"] - p["eye_h"] * 0.5, z_top, 3),
    ]))
    th = np.arange(HAFT_SEGS) / HAFT_SEGS * 2.0 * math.pi
    cs, sn = np.cos(th), np.sin(th)
    rx, ry = radii(zs)
    G = np.stack([
        rx[:, None] * cs[None, :],
        ry[:, None] * sn[None, :],
        np.broadcast_to(zs[:, None], (len(zs), HAFT_SEGS)),
    ], axis=2)
    M.grid(G, p["mats"]["wood"], "astil", closed=True, cap=True)
    return radii


# ------------------------------------------------------------------ eye, langets, spike

def eye(M, p):
    """Forged socket eye bulging proud of the cheeks; Rara adds bezel-set blue gems on both sides."""
    ze = p["z_eye"]
    hh = p["eye_h"] / 2.0
    rx, ry = p["eye_rx"], p["eye_ry"]
    m = p["mats"]
    mat_body = m["metal"]
    mat_col = m["trim_b"] if p["rara"] else m["edge"]

    prof = [
        (rx * 1.06, -hh),
        (rx * 1.11, -hh + 0.006),
        (rx * 0.99, -hh + 0.013),
        (rx * 1.03, 0.0),
        (rx * 0.99, hh - 0.013),
        (rx * 1.11, hh - 0.006),
        (rx * 1.06, hh),
    ]
    mats = [mat_col, mat_col, mat_body, mat_body, mat_col, mat_col]
    _ring_grid(M, (0, 0, ze), prof, HAFT_SEGS, mats, "ojo", sy=ry / rx, cap=False)

    if p["rara"]:
        for sd in (1, -1):
            ak.lathe(
                M, (0, sd * (ry - 0.0014), ze), (0, sd, 0),
                [(0.0114, -0.0020), (0.0114, 0.0016), (0.0096, 0.0026), (0.0080, 0.0012)],
                10, [m["trim"], mat_col, m["trim"]], "bisel_ojo", base=False,
            )
            ak.lathe(
                M, (0, sd * (ry - 0.0004), ze), (0, sd, 0),
                [(0.0084, -0.0010), (0.0084, 0.0012), (0.0060, 0.0038), (0.0020, 0.0046)],
                8, m["gema"], "gema_ojo", turn=math.pi / 8, base=False,
            )


def langets(M, p, radii):
    """Forged 3 mm thick chamfered metal straps with pointed ends and aligned rivets."""
    m = p["mats"]
    z_top = p["z_eye"] - p["eye_h"] * 0.5 + 0.016
    z_bot = p["z_eye"] - p["eye_h"] * 0.5 - p["langet_len"]
    z_taper = z_bot + 0.032
    zs = np.concatenate([np.linspace(z_top, z_taper, 5), [z_bot + 0.014, z_bot]])
    _, ry = radii(zs)

    wid = np.array([0.0140, 0.0132, 0.0126, 0.0122, 0.0120, 0.0066, 0.0008])
    thick = np.array([0.0030, 0.0030, 0.0030, 0.0030, 0.0030, 0.0023, 0.0012])
    mat_strap = m["trim"] if p["rara"] else m["metal"]
    mat_rivet = m["trim_b"] if p["rara"] else m["edge"]

    for sd in (1, -1):
        G = []
        for i in range(len(zs)):
            hw = float(wid[i]) * 0.5
            tk = float(thick[i])
            ch = min(0.0014, 0.72 * hw)
            r0 = float(ry[i])
            y_in = sd * (r0 - 0.0012)
            y_sh = sd * (r0 + tk * 0.52)
            y_out = sd * (r0 + tk)
            z = float(zs[i])
            G.append([
                (-hw, y_in, z),
                (-hw, y_sh, z),
                (-hw + ch, y_out, z),
                (hw - ch, y_out, z),
                (hw, y_sh, z),
                (hw, y_in, z),
            ])
        M.grid(G, mat_strap, "abrazadera", closed=True, cap=True)

        for fz in (0.24, 0.52, 0.78):
            zr = float(z_top + (z_bot - z_top) * fz)
            ryr = float(radii(zr)[1])
            ak.lathe(
                M, (0, sd * (ryr + 0.0028), zr), (0, sd, 0),
                [(0.0028, -0.0018), (0.0028, 0.0005), (0.0016, 0.0017)],
                5, mat_rivet, "remache", base=False,
            )


def spike(M, p):
    """Rara: 30 mm flared 6-leaf crown collar + 130 mm convex-diamond spike; Comun: low bevelled octagonal nut."""
    z0 = p["z_eye"] + p["eye_h"] * 0.5 - 0.004
    h = p["spike_h"] + 0.004
    rx, ry = p["eye_rx"], p["eye_ry"]
    m = p["mats"]

    if p["cap_kind"] == "espolon":
        segs = 24
        th = np.arange(segs) / segs * 2.0 * math.pi
        cs, sn = np.cos(th), np.sin(th)
        leaf = 1.0 - np.abs(((th * 6.0 / (2.0 * math.pi)) % 1.0) * 2.0 - 1.0)
        dz_leaf = 0.010
        dr_lean = dz_leaf * math.tan(math.radians(12.0))
        t_leaf = 0.0020
        r_bx, r_by = rx * 0.90, ry * 0.90
        z_base = z0 + 0.014
        z_leaf = z_base + dz_leaf * leaf
        rx_out = r_bx + dr_lean * leaf
        ry_out = r_by + dr_lean * leaf
        G_col = np.array([
            np.stack([rx * 1.02 * cs, ry * 1.02 * sn, np.full(segs, z0)], axis=1),
            np.stack([rx * 1.06 * cs, ry * 1.06 * sn, np.full(segs, z0 + 0.007)], axis=1),
            np.stack([r_bx * cs, r_by * sn, np.full(segs, z_base)], axis=1),
            np.stack([rx_out * cs, ry_out * sn, z_leaf], axis=1),
            np.stack([(rx_out - t_leaf) * cs, (ry_out - t_leaf) * sn, z_leaf], axis=1),
            np.stack([(r_bx - t_leaf) * cs, (r_by - t_leaf) * sn, np.full(segs, z_base)], axis=1),
            np.stack([rx * 0.42 * cs, ry * 0.42 * sn, np.full(segs, z_base + 0.012)], axis=1),
        ])
        M.grid(G_col, np.array([m["trim"], m["trim_b"], m["trim_b"], m["trim_b"], m["trim"], m["trim"]])[:, None], "cuello_punta", closed=True, cap=False)

        # 8-vertex diamond cross-section: crisp corners at 0/90/180/270 deg, convex bow at 45/135/225/315 deg
        sp_th = np.arange(8) / 8.0 * 2.0 * math.pi
        rad_k = np.where(np.arange(8) % 2 == 1, 0.77, 1.0)
        sp_ring = np.stack([rad_k * np.cos(sp_th), 0.76 * rad_k * np.sin(sp_th), np.zeros(8)], axis=1)
        sp_prof = [(0.0135, 0.012), (0.0155, 0.030), (0.0124, 0.064), (0.0072, 0.115), (0.0006, h)]
        G_sp = [np.array((0.0, 0.0, z0 + hz)) + r * sp_ring for r, hz in sp_prof]
        M.grid(G_sp, np.array([m["metal"], m["edge"], m["edge"], m["edge"]])[:, None], "pincho", closed=True, cap=True, base=False)
    else:
        z_tapa = z0 - 0.0015
        cap_prof = [
            (rx * 0.92, 0.0),
            (rx * 1.12, 0.004),
            (rx * 1.07, 0.008),
            (rx * 0.96, 0.014),
            (rx * 0.80, 0.021),
            (rx * 0.56, 0.027),
            (rx * 0.30, 0.031),
            (rx * 0.18, 0.032),
        ]
        ak.lathe(
            M, (0, 0, z_tapa), (0, 0, 1), cap_prof, HAFT_SEGS,
            m["metal"], "tapa_ojo", sy=ry / rx, base=True,
        )


# ------------------------------------------------------------------ symmetric crescent blades

def _bez3(p0, p1, p2, p3, t):
    u = 1.0 - t
    return (u ** 3) * p0 + 3 * (u ** 2) * t * p1 + 3 * u * (t ** 2) * p2 + (t ** 3) * p3


def _edge_curve(v, H, W, rx_arc, nicks, phi_max=math.radians(65.0)):
    """Convex crescent cutting edge (x, z) and outward unit normal for v in [-1, 1]."""
    v = np.asarray(v, float)
    phi = v * phi_max
    x = W - rx_arc * (1.0 - np.cos(phi))
    z = H * np.sin(phi) / math.sin(phi_max)
    dx = -rx_arc * np.sin(phi) * phi_max
    dz = H * np.cos(phi) * phi_max / math.sin(phi_max)
    ln = np.hypot(dx, dz)
    nx, nz = dz / ln, -dx / ln
    if nicks:
        bite = np.zeros_like(v)
        for vn in nicks:
            bite += 0.0015 * np.maximum(1.0 - np.abs(v - vn) / 0.025, 0.0)
        x -= nx * bite
        z -= nz * bite
    return x, z, nx, nz


def _top_rim(u, x_root, h_root, neck_x, neck_h, x_tip, z_tip, hook):
    """Smooth upper neck-to-horn curve (x, z) for u in [0, 1]; Rara has one sharp hook point at u=0.62."""
    scalar = np.ndim(u) == 0
    u = np.atleast_1d(np.asarray(u, float))
    x = np.empty_like(u)
    z = np.empty_like(u)
    if hook:
        u_neck, u_hook = 0.20, 0.62
        m0 = u <= u_neck
        m1 = (u > u_neck) & (u <= u_hook)
        m2 = u > u_hook
        if np.any(m0):
            t = np.clip(u[m0] / u_neck, 0.0, 1.0)
            pts = _bez3(
                np.array((x_root, h_root))[:, None],
                np.array((x_root + 0.015, h_root))[:, None],
                np.array((neck_x - 0.012, neck_h))[:, None],
                np.array((neck_x, neck_h))[:, None],
                t[None, :],
            )
            x[m0], z[m0] = pts[0], pts[1]
        if np.any(m1):
            t = np.clip((u[m1] - u_neck) / (u_hook - u_neck), 0.0, 1.0)
            pts = _bez3(
                np.array((neck_x, neck_h))[:, None],
                np.array((neck_x + 0.028, neck_h))[:, None],
                np.array((0.114, 0.078))[:, None],
                np.array((0.124, 0.112))[:, None],
                t[None, :],
            )
            x[m1], z[m1] = pts[0], pts[1]
        if np.any(m2):
            t = np.clip((u[m2] - u_hook) / (1.0 - u_hook), 0.0, 1.0)
            pts = _bez3(
                np.array((0.124, 0.112))[:, None],
                np.array((0.072, 0.136))[:, None],
                np.array((x_tip + 0.012, z_tip - 0.038))[:, None],
                np.array((x_tip, z_tip))[:, None],
                t[None, :],
            )
            x[m2], z[m2] = pts[0], pts[1]
    else:
        u_neck = 0.22
        m0 = u <= u_neck
        if np.any(m0):
            t = np.clip(u[m0] / u_neck, 0.0, 1.0)
            pts = _bez3(
                np.array((x_root, h_root))[:, None],
                np.array((x_root + 0.016, h_root))[:, None],
                np.array((neck_x - 0.012, neck_h))[:, None],
                np.array((neck_x, neck_h))[:, None],
                t[None, :],
            )
            x[m0], z[m0] = pts[0], pts[1]
        if np.any(~m0):
            t = np.clip((u[~m0] - u_neck) / (1.0 - u_neck), 0.0, 1.0)
            pts = _bez3(
                np.array((neck_x, neck_h))[:, None],
                np.array((neck_x + 0.036, neck_h))[:, None],
                np.array((x_tip + 0.012, z_tip - 0.040))[:, None],
                np.array((x_tip, z_tip))[:, None],
                t[None, :],
            )
            x[~m0], z[~m0] = pts[0], pts[1]
    return (float(x[0]), float(z[0])) if scalar else (x, z)


def _sample_adaptive(eval_fn, base_us, fixed_us=(), max_deg=5.5, max_passes=7, max_pts=None):
    """Refines base_us until no interior segment turn angle exceeds max_deg (except at fixed_us)."""
    us = np.array(sorted(set(float(v) for v in base_us) | set(float(v) for v in fixed_us)))
    for _ in range(max_passes):
        x, z = eval_fn(us)
        dx, dz = np.diff(x), np.diff(z)
        seg_ang = {}
        for i in range(1, len(us) - 1):
            if any(abs(us[i] - fu) < 1e-9 for fu in fixed_us):
                continue
            cross = abs(dx[i - 1] * dz[i] - dz[i - 1] * dx[i])
            dot = dx[i - 1] * dx[i] + dz[i - 1] * dz[i]
            ang = math.degrees(math.atan2(cross, dot))
            if ang > max_deg:
                for k in (i - 1, i):
                    if us[k + 1] - us[k] > 1e-4:
                        seg_ang[k] = max(seg_ang.get(k, 0.0), ang)
        if not seg_ang:
            break
        order = sorted(seg_ang, key=seg_ang.__getitem__, reverse=True)
        if max_pts is not None:
            room = max_pts - len(us)
            if room <= 0:
                break
            order = order[:room]
        mids = [0.5 * (us[k] + us[k + 1]) for k in order]
        us = np.array(sorted(np.concatenate([us, mids])))
    return us


def _rdp_idx(pts, tol):
    """Indices kept by Ramer-Douglas-Peucker simplification on 2D polyline pts."""
    def rec(i0, i1):
        if i1 - i0 < 2:
            return [i0, i1]
        a, b = pts[i0], pts[i1]
        ab = b - a
        ln = math.hypot(ab[0], ab[1])
        q = pts[i0:i1 + 1] - a
        e = np.abs(ab[0] * q[:, 1] - ab[1] * q[:, 0]) / max(ln, 1e-12)
        k = i0 + int(e.argmax())
        if e[k - i0] > tol:
            return rec(i0, k)[:-1] + rec(k, i1)
        return [i0, i1]
    return rec(0, len(pts) - 1)


def _inward_miter(x, z, fixed_mask=None, max_scale=1.6):
    """Unit inward normal (pointing toward +X, -Z interior of top blade) with clamped miter at corners."""
    n = len(x)
    dx, dz = np.diff(x), np.diff(z)
    ln = np.maximum(np.hypot(dx, dz), 1e-12)
    nx, nz = dz / ln, -dx / ln          # right-hand normal of (+X, +Z) tangent points (+X, -Z) inward
    mx, mz = np.empty(n), np.empty(n)
    mx[0], mz[0] = nx[0], nz[0]
    mx[-1], mz[-1] = nx[-1], nz[-1]
    for i in range(1, n - 1):
        ax, az = nx[i - 1] + nx[i], nz[i - 1] + nz[i]
        al = math.hypot(ax, az)
        if al < 1e-9:
            mx[i], mz[i] = nx[i], nz[i]
        else:
            ux, uz = ax / al, az / al
            dot = max(ux * nx[i] + uz * nz[i], 1.0 / max_scale)
            scale = min(1.0 / dot, max_scale) if (fixed_mask is None or fixed_mask[i]) else 1.0 / max(ux * nx[i] + uz * nz[i], 0.5)
            mx[i], mz[i] = ux * scale, uz * scale
    return mx, mz


def blade(M, p):
    """Symmetric double-bit axe blades (+X and -X) with volume, 70% ridge, flat ground,
    2.5 mm spine chamfer, pointed horns, adaptive concave outline, hammered Comun or Rara groove/trim."""
    ze = p["z_eye"]
    H = p["blade_h"] / 2.0
    W = p["half_w"]
    rx_arc = 0.122 if p["rara"] else 0.086
    phi_max = math.radians(65.0)
    x_root = 0.010
    h_root = p["eye_h"] * 0.40
    bev_c = p["bevel_w"]
    t_bev = p["bevel_t"]
    t_edge = p["edge_t"]
    m = p["mats"]

    # Dense cutting-edge & shoulder lookups (bevel tapers to 0 over last 25 mm)
    v_dense = np.linspace(0.0, 1.0, 201)
    xe_d, ze_d, nxe_d, nze_d = _edge_curve(v_dense, H, W, rx_arc, None, phi_max)
    s_dense = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(xe_d), np.diff(ze_d)))])
    s_half_total = float(s_dense[-1])
    dist_tip_d = s_half_total - s_dense
    t_tip_d = np.clip(dist_tip_d / 0.025, 0.0, 1.0)
    bw_d = bev_c * (1.0 - 0.10 * v_dense ** 2) * (t_tip_d ** 0.85)
    xs_pos = xe_d - bw_d * nxe_d
    zs_pos = np.maximum.accumulate(ze_d - bw_d * nze_d)
    t_bev_pos = t_edge + (t_bev - t_edge) * (t_tip_d ** 0.75)

    x_tip, z_tip = float(xe_d[-1]), float(ze_d[-1])

    def eval_top(u):
        return _top_rim(u, x_root, h_root, p["neck_x"], p["neck_h"], x_tip, z_tip, p["hook"])

    # Grid v-stations (-1..1): Rara adds 12 samples over the 35 mm groove taper; Comun lowers to <=3000 tris
    if p["rara"]:
        v_tap = np.interp(np.linspace(0.016, 0.056, 12), dist_tip_d[::-1], v_dense[::-1])
        vs = list(np.concatenate([
            np.linspace(-0.48, 0.48, 5),
            -v_tap[::-1],
            v_tap,
            [-1.0, 1.0],
        ]))
    else:
        vs = list(np.linspace(-1.0, 1.0, 21))
    for vn in p["nicks"]:
        vs.extend((vn - 0.025, vn, vn + 0.025))
    vs = np.array(sorted(vs))
    vs = vs[np.concatenate([[True], np.diff(vs) > 0.004])]
    if len(vs) % 2 == 0:
        # Keep nv odd when 2:1 cheek coarsening is active so vin(i, nv_in - 1) exists
        k_gap = int(np.argmax(np.diff(vs)))
        vs = np.sort(np.append(vs, 0.5 * (vs[k_gap] + vs[k_gap + 1])))
    nv = len(vs)
    nv_in = nv - 2
    vs_in = vs[1:-1]
    w_in = (vs_in + 1.0) / 2.0

    # Grid u-stations (0..1 on cheek)
    u_ridge = 0.70
    if p["rara"]:
        u_cheek = np.array([0.0, 0.14, 0.38, 0.62, u_ridge, 0.88, 0.92, 0.96, 1.0])
        fixed_us = (0.62,)
        coarse_end = 4
    else:
        u_cheek = np.array([0.0, 0.08, 0.18, 0.30, 0.43, 0.56, u_ridge, 0.80, 0.90, 1.0])
        fixed_us = ()
        coarse_end = 5
    n_in = len(u_cheek)

    # Adaptive rim u-stations (superset of u_cheek) guaranteeing smooth concave outline
    u_rim = _sample_adaptive(
        eval_top, u_cheek, fixed_us=fixed_us,
        max_deg=9.0 if p["rara"] else 7.0,
        max_pts=24 if p["rara"] else 28,
    )
    n_rim = len(u_rim)
    idx_map = [int(np.argmin(np.abs(u_rim - u))) for u in u_cheek]

    # Build dense lookup of the 70%-width ridge curve (u = 0.70) so cheek_y aligns exactly with mesh
    c00, c01 = np.array((x_root, -h_root)), np.array((x_root, h_root))
    c10, c11 = np.array((x_tip, -z_tip)), np.array((x_tip, z_tip))
    xr_top, zr_top = eval_top(u_ridge)
    w_d = (v_dense + 1.0) / 2.0
    px_r_d = (
        (1 - u_ridge) * x_root + u_ridge * xs_pos
        + (1 - w_d) * xr_top + w_d * xr_top
        - ((1 - u_ridge) * (1 - w_d) * c00[0] + (1 - u_ridge) * w_d * c01[0] + u_ridge * (1 - w_d) * c10[0] + u_ridge * w_d * c11[0])
    )
    pz_r_d = (
        (1 - u_ridge) * (v_dense * h_root) + u_ridge * zs_pos
        + (1 - w_d) * (-zr_top) + w_d * zr_top
        - ((1 - u_ridge) * (1 - w_d) * c00[1] + (1 - u_ridge) * w_d * c01[1] + u_ridge * (1 - w_d) * c10[1] + u_ridge * w_d * c11[1])
    )
    pz_r_d = np.maximum.accumulate(pz_r_d)

    def cheek_y(x, z_rel, groove_val=0.0):
        x, z_rel = np.broadcast_arrays(np.asarray(x, float), np.asarray(z_rel, float))
        az = np.abs(z_rel)
        xs = np.interp(az, zs_pos, xs_pos)
        t_bev_z = np.interp(az, zs_pos, t_bev_pos)
        xr = np.minimum(np.interp(az, pz_r_d, px_r_d), xs - 1e-4)

        # Eye bulge (21.5 mm at x=0, cheek root 14.8 mm at x=0.018) blended softly over 25 mm (0.018..0.043)
        b_eye = 0.5 * (1.0 + np.cos(math.pi * np.clip((x - 0.018) / 0.025, 0.0, 1.0)))

        # Concave cheek section from eye (x=0.018) to subtle 70%-width ridge xr
        s_conc = np.clip((x - 0.018) / np.maximum(xr - 0.018, 1e-4), 0.0, 1.0)
        z_tip_fade = np.clip((z_tip - az) / 0.028, 0.0, 1.0)
        y_ridge = np.maximum(t_bev_z, 0.0028 + 0.0034 * (z_tip_fade ** 0.7))
        y_base = 0.0076 + (y_ridge - 0.0076) * s_conc
        hollow = 0.0040 * (np.sin(math.pi * s_conc) ** 1.15) * (0.45 + 0.55 * z_tip_fade)
        y_conc = y_base - hollow + 0.0072 * b_eye

        # Ground flat from 70%-width ridge xr to bevel shoulder xs
        s_flat = np.clip((x - xr) / np.maximum(xs - xr, 1e-4), 0.0, 1.0)
        y_flat = y_ridge * (1.0 - s_flat) + t_bev_z * s_flat

        y = np.where(x <= xr, y_conc, y_flat) - groove_val
        return np.maximum(y, t_edge)

    # Comun soft hammered facets (0.4 mm amplitude, 12..20 mm size), separate seeds for +Y and -Y
    def make_hammer(seed_off):
        rng_h = np.random.default_rng(p["seed"] + seed_off)
        n_hits = 150
        hx = rng_h.uniform(0.032, W - 0.018, n_hits)
        hz = rng_h.uniform(-H * 0.92, H * 0.92, n_hits)
        hr = rng_h.uniform(0.006, 0.010, n_hits)
        return hx, hz, hr

    ham_p, ham_m = (make_hammer(99), make_hammer(199)) if not p["rara"] else (None, None)

    def hammer_off(px, pz, ham, fade):
        if ham is None:
            return 0.0
        hx, hz, hr = ham
        d2 = ((px[..., None] - hx) ** 2 + (pz[..., None] - hz) ** 2) / (hr ** 2)
        dent = -0.0004 * np.maximum(1.0 - np.min(d2, axis=-1), 0.0)
        return dent * fade

    # Cutting edge curves at all vs (length nv)
    xe_clean, ze_clean, nxe, nze = _edge_curve(vs, H, W, rx_arc, None, phi_max)
    xe_nick, ze_nick, _, _ = _edge_curve(vs, H, W, rx_arc, p["nicks"], phi_max)
    s_vs = np.interp(np.abs(vs), v_dense, s_dense)
    dist_tip_v = s_half_total - s_vs
    t_tip_v = np.clip(dist_tip_v / 0.025, 0.0, 1.0)
    bw_v = bev_c * (1.0 - 0.10 * vs ** 2) * (t_tip_v ** 0.85)
    x_sh_v = xe_clean - bw_v * nxe
    z_sh_v = ze_clean - bw_v * nze
    arc_s = np.concatenate([[0.0], np.cumsum(np.hypot(np.diff(xe_nick), np.diff(ze_nick)))])

    # Interior Coons grid (i = 0..n_in-1, j = 1..nv-2 -> length nv_in)
    x_sh_in, z_sh_in = x_sh_v[1:-1], z_sh_v[1:-1]
    nxe_in, nze_in = nxe[1:-1], nze[1:-1]
    dist_tip_in = dist_tip_v[1:-1]
    x_top_in, z_top_in = eval_top(u_cheek)
    x_bot_in, z_bot_in = x_top_in, -z_top_in

    # Rara groove: 5 mm wide, 1.2 mm deep, tapering smoothly in width and depth over last 35 mm (dist_tip 55 mm -> 20 mm)
    t_gr = np.clip((dist_tip_in - 0.020) / 0.035, 0.0, 1.0)
    s_gr = t_gr * t_gr * (3.0 - 2.0 * t_gr)
    hw_gr = 0.0025 * (0.12 + 0.88 * s_gr)
    dp_gr = 0.0012 * s_gr
    t_al = np.clip((dist_tip_in - 0.010) / 0.012, 0.0, 1.0)
    alpha_gr = t_al * t_al * (3.0 - 2.0 * t_al)
    gr_i = (5, 6, 7) if p["rara"] else (8, 9, 10)

    v_in_verts = []
    vin_map = {}
    for i, u in enumerate(u_cheek):
        px = (
            (1 - u) * x_root + u * x_sh_in
            + (1 - w_in) * x_bot_in[i] + w_in * x_top_in[i]
            - ((1 - u) * (1 - w_in) * c00[0] + (1 - u) * w_in * c01[0] + u * (1 - w_in) * c10[0] + u * w_in * c11[0])
        )
        pz = (
            (1 - u) * (vs_in * h_root) + u * z_sh_in
            + (1 - w_in) * z_bot_in[i] + w_in * z_top_in[i]
            - ((1 - u) * (1 - w_in) * c00[1] + (1 - u) * w_in * c01[1] + u * (1 - w_in) * c10[1] + u * w_in * c11[1])
        )
        gr = np.zeros(nv_in)
        if p["groove"] and i in gr_i:
            d_off = (0.0085 + hw_gr) if i == gr_i[0] else (0.0085 if i == gr_i[1] else 0.0085 - hw_gr)
            px_g = x_sh_in - d_off * nxe_in
            pz_g = z_sh_in - d_off * nze_in
            px = px * (1.0 - alpha_gr) + px_g * alpha_gr
            pz = pz * (1.0 - alpha_gr) + pz_g * alpha_gr
            if i == gr_i[1]:
                gr = dp_gr

        fade_h = np.clip((px - 0.032) / 0.015, 0.0, 1.0) * np.clip((1.0 - u) / 0.12, 0.0, 1.0) * np.clip((1.0 - np.abs(vs_in)) / 0.10, 0.0, 1.0)
        py_p = cheek_y(px, pz, gr) + hammer_off(px, pz, ham_p, fade_h)
        py_m = cheek_y(px, pz, gr) + hammer_off(px, pz, ham_m, fade_h)
        step = 2 if i <= coarse_end else 1
        for k in range(0, nv_in, step):
            vin_map[(i, k)] = len(v_in_verts)
            v_in_verts.append((float(px[k]), float(py_p[k]), float(ze + pz[k])))
        for m_col in range(0, nv_in, step):
            idx_orig = nv_in - 1 - m_col
            vin_map[(i, nv_in + m_col)] = len(v_in_verts)
            v_in_verts.append((float(px[idx_orig]), float(-py_m[idx_orig]), float(ze + pz[idx_orig])))

    # Rim & 2.5 mm chamfer curves along adaptive u_rim
    xr_u, zr_u = eval_top(u_rim)
    fixed_mask = np.array([any(abs(u - fu) < 1e-9 for fu in fixed_us) for u in u_rim])
    mx_in, mz_in = _inward_miter(xr_u, zr_u, fixed_mask=fixed_mask, max_scale=1.5)
    yr_u = cheek_y(xr_u, zr_u)
    ch_u = np.minimum(0.0025, 0.55 * yr_u) * np.clip((1.0 - u_rim) / 0.12, 0.0, 1.0)
    # Keep last point exact at horn tip (x_tip, +-t_edge, ze +- z_tip)
    yr_u[-1] = t_edge
    ch_u[-1] = 0.0

    def make_rim_verts(sz):
        rp = np.stack([xr_u + mx_in * ch_u, yr_u, ze + sz * (zr_u + mz_in * ch_u)], axis=1)
        sp = np.stack([xr_u, yr_u - ch_u, ze + sz * zr_u], axis=1)
        sm = np.stack([xr_u, -(yr_u - ch_u), ze + sz * zr_u], axis=1)
        rm = np.stack([xr_u + mx_in * ch_u, -yr_u, ze + sz * (zr_u + mz_in * ch_u)], axis=1)
        return rp, sp, sm, rm

    rp_t_v, sp_t_v, sm_t_v, rm_t_v = make_rim_verts(1.0)
    rp_b_v, sp_b_v, sm_b_v, rm_b_v = make_rim_verts(-1.0)

    ed_p_v = np.stack([xe_nick[1:-1], np.full(nv_in, t_edge), ze + ze_nick[1:-1]], axis=1)
    ed_m_v = np.stack([xe_nick[1:-1], np.full(nv_in, -t_edge), ze + ze_nick[1:-1]], axis=1)

    # Assemble flat vertex array and index offsets
    V_parts = [
        np.array(v_in_verts, float),
        rp_t_v, sp_t_v, sm_t_v, rm_t_v,
        rp_b_v, sp_b_v, sm_b_v, rm_b_v,
        ed_p_v, ed_m_v,
    ]
    ed_sub = {}
    b_top = len(v_in_verts)
    b_bot = b_top + 4 * n_rim
    b_ed = b_bot + 4 * n_rim
    if p["rara"] and nv > 3:
        j_idx = np.arange(1, nv - 2)
        v1 = vs[j_idx] + (vs[j_idx + 1] - vs[j_idx]) / 3.0
        v2 = vs[j_idx] + 2.0 * (vs[j_idx + 1] - vs[j_idx]) / 3.0
        v_sub = np.empty(2 * len(j_idx), float)
        v_sub[0::2] = v1
        v_sub[1::2] = v2
        xe_sub, ze_sub, _, _ = _edge_curve(v_sub, H, W, rx_arc, p["nicks"], phi_max)
        sub_p_v = np.stack([xe_sub, np.full(len(v_sub), t_edge), ze + ze_sub], axis=1)
        sub_m_v = np.stack([xe_sub, np.full(len(v_sub), -t_edge), ze + ze_sub], axis=1)
        V_parts.extend([sub_p_v, sub_m_v])
        b_sub = b_ed + 2 * nv_in
        for k, j in enumerate(j_idx):
            j = int(j)
            d01 = math.hypot(float(xe_sub[2 * k] - xe_nick[j]), float(ze_sub[2 * k] - ze_nick[j]))
            d12 = math.hypot(float(xe_sub[2 * k + 1] - xe_sub[2 * k]), float(ze_sub[2 * k + 1] - ze_sub[2 * k]))
            d23 = math.hypot(float(xe_nick[j + 1] - xe_sub[2 * k + 1]), float(ze_nick[j + 1] - ze_sub[2 * k + 1]))
            dtot = max(d01 + d12 + d23, 1e-12)
            s0, s1 = float(arc_s[j]), float(arc_s[j + 1])
            se1 = s0 + (s1 - s0) * (d01 / dtot)
            se2 = s0 + (s1 - s0) * ((d01 + d12) / dtot)
            ed_sub[j] = (
                b_sub + 2 * k,
                b_sub + 2 * k + 1,
                b_sub + len(v_sub) + 2 * k,
                b_sub + len(v_sub) + 2 * k + 1,
                se1,
                se2,
            )
    V_flat = np.vstack(V_parts)

    def vin(i, c):
        return vin_map[(i, c)]

    rp_t = [b_top + k for k in range(n_rim)]
    sp_t = [b_top + n_rim + k for k in range(n_rim)]
    sm_t = [b_top + 2 * n_rim + k for k in range(n_rim)]
    rm_t = [b_top + 3 * n_rim + k for k in range(n_rim)]
    rp_b = [b_bot + k for k in range(n_rim)]
    sp_b = [b_bot + n_rim + k for k in range(n_rim)]
    sm_b = [b_bot + 2 * n_rim + k for k in range(n_rim)]
    rm_b = [b_bot + 3 * n_rim + k for k in range(n_rim)]
    ed_p = [rp_b[-1]] + [b_ed + j for j in range(nv_in)] + [rp_t[-1]]
    ed_m = [rm_b[-1]] + [b_ed + nv_in + j for j in range(nv_in)] + [rm_t[-1]]

    F, fm, uvs = [], [], []
    m_ch, m_bv = m["cheek"], m["bevel"]

    def add_face(poly, mat_id, uv_list=None):
        F.append(poly)
        fm.append(mat_id)
        uvs.append([(V_flat[idx, 0], V_flat[idx, 2] - ze) for idx in poly] if uv_list is None else uv_list)

    # 1. Interior cheek faces (with optional 2:1 coarsening across coarse_end)
    for i in range(n_in - 1):
        s0 = 2 if i <= coarse_end else 1
        s1 = 2 if (i + 1) <= coarse_end else 1
        if s0 == s1:
            for c in range(0, nv_in - s0, s0):
                add_face([vin(i, c), vin(i, c + s0), vin(i + 1, c + s0), vin(i + 1, c)], m_ch)
            for c in range(nv_in, 2 * nv_in - s0, s0):
                add_face([vin(i, c), vin(i, c + s0), vin(i + 1, c + s0), vin(i + 1, c)], m_ch)
        else:
            for c in range(0, nv_in - 2, 2):
                add_face([vin(i, c), vin(i + 1, c + 1), vin(i + 1, c)], m_ch)
                add_face([vin(i, c), vin(i, c + 2), vin(i + 1, c + 1)], m_ch)
                add_face([vin(i, c + 2), vin(i + 1, c + 2), vin(i + 1, c + 1)], m_ch)
            for c in range(nv_in, 2 * nv_in - 2, 2):
                add_face([vin(i, c), vin(i + 1, c + 1), vin(i + 1, c)], m_ch)
                add_face([vin(i, c), vin(i, c + 2), vin(i + 1, c + 1)], m_ch)
                add_face([vin(i, c + 2), vin(i + 1, c + 2), vin(i + 1, c + 1)], m_ch)

    # 2. Rim 2.5 mm chamfers & spine flats
    for k in range(n_rim - 1):
        add_face([rp_t[k], sp_t[k], sp_t[k + 1], rp_t[k + 1]], m_ch)
        add_face([sp_t[k], sm_t[k], sm_t[k + 1], sp_t[k + 1]], m_ch)
        add_face([sm_t[k], rm_t[k], rm_t[k + 1], sm_t[k + 1]], m_ch)
        add_face([sp_b[k], rp_b[k], rp_b[k + 1], sp_b[k + 1]], m_ch)
        add_face([sm_b[k], sp_b[k], sp_b[k + 1], sm_b[k + 1]], m_ch)
        add_face([rm_b[k], sm_b[k], sm_b[k + 1], rm_b[k + 1]], m_ch)

    # 3. Watertight zipper stitching between interior cheek rows and adaptive rim rows
    for i in range(n_in - 1):
        k0, k1 = idx_map[i], idx_map[i + 1]
        in_tp, in_tp_n = vin(i, nv_in - 1), vin(i + 1, nv_in - 1)
        in_bp, in_bp_n = vin(i, 0), vin(i + 1, 0)
        in_tm, in_tm_n = vin(i, nv_in), vin(i + 1, nv_in)
        in_bm, in_bm_n = vin(i, 2 * nv_in - 1), vin(i + 1, 2 * nv_in - 1)
        if k1 == k0 + 1:
            add_face([in_tp, rp_t[k0], rp_t[k1], in_tp_n], m_ch)
            add_face([rp_b[k0], in_bp, in_bp_n, rp_b[k1]], m_ch)
            add_face([in_tm, in_tm_n, rm_t[k1], rm_t[k0]], m_ch)
            add_face([rm_b[k0], rm_b[k1], in_bm_n, in_bm], m_ch)
        else:
            mid = (k0 + k1) // 2
            for k in range(k0, mid):
                add_face([in_tp, rp_t[k], rp_t[k + 1]], m_ch)
                add_face([rp_b[k], in_bp, rp_b[k + 1]], m_ch)
                add_face([in_tm, rm_t[k + 1], rm_t[k]], m_ch)
                add_face([rm_b[k], rm_b[k + 1], in_bm], m_ch)
            add_face([in_tp, rp_t[mid], in_tp_n], m_ch)
            add_face([in_tp_n, rp_t[mid], rp_t[mid + 1]], m_ch)
            add_face([in_bp, in_bp_n, rp_b[mid]], m_ch)
            add_face([rp_b[mid], in_bp_n, rp_b[mid + 1]], m_ch)
            add_face([in_tm, in_tm_n, rm_t[mid]], m_ch)
            add_face([in_tm_n, rm_t[mid + 1], rm_t[mid]], m_ch)
            add_face([rm_b[mid], in_bm_n, in_bm], m_ch)
            add_face([rm_b[mid], rm_b[mid + 1], in_bm_n], m_ch)
            for k in range(mid + 1, k1):
                add_face([in_tp_n, rp_t[k], rp_t[k + 1]], m_ch)
                add_face([rp_b[k], in_bp_n, rp_b[k + 1]], m_ch)
                add_face([in_tm_n, rm_t[k + 1], rm_t[k]], m_ch)
                add_face([rm_b[k], rm_b[k + 1], in_bm_n], m_ch)

    # 4. Sharp bevel (with pointed tip triangles at j=0 and j=nv-2) and cutting-edge cap
    sh_p = [rp_b[-1]] + [vin(n_in - 1, c) for c in range(nv_in)] + [rp_t[-1]]
    sh_m = [rm_b[-1]] + [vin(n_in - 1, 2 * nv_in - 1 - c) for c in range(nv_in)] + [rm_t[-1]]
    for j in range(nv - 1):
        s0, s1 = float(arc_s[j]), float(arc_s[j + 1])
        if j == 0:
            add_face([sh_p[0], ed_p[1], sh_p[1]], m_bv, [(ak.TILE, s0), (0.0, s1), (ak.TILE, s1)])
            add_face([sh_m[0], sh_m[1], ed_m[1]], m_bv, [(ak.TILE, s0), (ak.TILE, s1), (0.0, s1)])
        elif j == nv - 2:
            add_face([sh_p[j], sh_p[j + 1], ed_p[j]], m_bv, [(ak.TILE, s0), (ak.TILE, s1), (0.0, s0)])
            add_face([sh_m[j], ed_m[j], sh_m[j + 1]], m_bv, [(ak.TILE, s0), (0.0, s0), (ak.TILE, s1)])
        elif j in ed_sub:
            ep1, ep2, em1, em2, se1, se2 = ed_sub[j]
            ap, bp, a0p, b0p = sh_p[j], sh_p[j + 1], ed_p[j], ed_p[j + 1]
            am, bm, a0m, b0m = sh_m[j], sh_m[j + 1], ed_m[j], ed_m[j + 1]
            add_face([ap, ep1, a0p], m_bv, [(ak.TILE, s0), (0.0, se1), (0.0, s0)])
            add_face([ap, ep2, ep1], m_bv, [(ak.TILE, s0), (0.0, se2), (0.0, se1)])
            add_face([ap, bp, ep2], m_bv, [(ak.TILE, s0), (ak.TILE, s1), (0.0, se2)])
            add_face([bp, b0p, ep2], m_bv, [(ak.TILE, s1), (0.0, s1), (0.0, se2)])
            add_face([am, a0m, em1], m_bv, [(ak.TILE, s0), (0.0, s0), (0.0, se1)])
            add_face([am, em1, em2], m_bv, [(ak.TILE, s0), (0.0, se1), (0.0, se2)])
            add_face([am, em2, bm], m_bv, [(ak.TILE, s0), (0.0, se2), (ak.TILE, s1)])
            add_face([bm, em2, b0m], m_bv, [(ak.TILE, s1), (0.0, se2), (0.0, s1)])
            add_face([a0p, ep1, em1, a0m], m_bv)
            add_face([ep1, ep2, em2, em1], m_bv)
            add_face([ep2, b0p, b0m, em2], m_bv)
            continue
        else:
            add_face([sh_p[j], sh_p[j + 1], ed_p[j + 1], ed_p[j]], m_bv, [(ak.TILE, s0), (ak.TILE, s1), (0.0, s1), (0.0, s0)])
            add_face([sh_m[j], ed_m[j], ed_m[j + 1], sh_m[j + 1]], m_bv, [(ak.TILE, s0), (0.0, s0), (0.0, s1), (ak.TILE, s1)])
        add_face([ed_p[j], ed_p[j + 1], ed_m[j + 1], ed_m[j]], m_bv)

    # Add +X blade and mirrored -X blade (shell named "hoja" keeps ridges > 7 deg crisp)
    M.faces(V_flat, F, fm, uvs, "hoja")
    V_left = V_flat * (-1.0, 1.0, 1.0)
    F_left = [q[::-1] for q in F]
    uvs_left = [t[::-1] for t in uvs]
    M.faces(V_left, F_left, fm, uvs_left, "hoja")

    # Build BVH on the final triangulated +X blade mesh for exact surface Y placement
    if p["border"] or p["ornament"]:
        F_tris = []
        for f in F:
            if len(f) == 3:
                F_tris.append(f)
            else:
                F_tris.append([f[0], f[1], f[2]])
                F_tris.append([f[0], f[2], f[3]])
        bvh_blade = BVHTree.FromPolygons(V_flat.tolist(), F_tris)

        def mesh_y(px, pz):
            for ox_e, oz_e in ((0.0, 0.0), (1e-6, 1e-6), (-1e-6, -1e-6)):
                loc, _, _, _ = bvh_blade.ray_cast((float(px) + ox_e, 0.5, float(ze + pz) + oz_e), (0.0, -1.0, 0.0), 1.0)
                if loc is not None and loc.y > 0.0:
                    return float(loc.y)
            return float(cheek_y(px, pz))

    # Rara: continuous 3-sided gold border offset 4 mm inward from dense outline, tapering to 0 at 12 mm before tip
    if p["border"]:
        u_dense = np.unique(np.concatenate([np.linspace(0.015, 1.0, 400), [0.20, 0.62]]))
        ox, oz = eval_top(u_dense)
        ds_o = np.hypot(np.diff(ox), np.diff(oz))
        s_cum = np.concatenate([[0.0], np.cumsum(ds_o)])
        s_tip_o = s_cum[-1] - s_cum

        px_list, pz_list, stip_list = [], [], []
        dx_p = dz_p = nx_p = nz_p = 0.0
        has_prev = False
        corner_pt = None
        for k in range(len(ox) - 1):
            dx, dz = float(ox[k + 1] - ox[k]), float(oz[k + 1] - oz[k])
            ln = math.hypot(dx, dz)
            if ln < 1e-12:
                continue
            nx, nz = dz / ln, -dx / ln
            if has_prev:
                ln_p = math.hypot(dx_p, dz_p)
                if (dx_p * dz - dz_p * dx) / max(ln_p * ln, 1e-12) > 0.35:
                    ax, az = nx_p + nx, nz_p + nz
                    al = math.hypot(ax, az)
                    if al > 1e-9:
                        ux, uz = ax / al, az / al
                        dot = max(ux * nx + uz * nz, 0.5)
                        sc_m = min(1.0 / dot, 1.8)
                        cx = float(ox[k]) + 0.004 * sc_m * ux
                        cz = float(oz[k]) + 0.004 * sc_m * uz
                        px_list.append(cx)
                        pz_list.append(cz)
                        stip_list.append(float(s_tip_o[k]))
                        corner_pt = (cx, cz)
            px_list.append(0.5 * float(ox[k] + ox[k + 1]) + 0.004 * nx)
            pz_list.append(0.5 * float(oz[k] + oz[k + 1]) + 0.004 * nz)
            stip_list.append(0.5 * float(s_tip_o[k] + s_tip_o[k + 1]))
            dx_p, dz_p, nx_p, nz_p, has_prev = dx, dz, nx, nz, True

        P_off = np.column_stack([px_list, pz_list])
        S_off = np.asarray(stip_list, float)
        A_seg = np.column_stack([ox[:-1], oz[:-1]])
        B_seg = np.column_stack([ox[1:], oz[1:]])
        d_out = ak.seg_dist(P_off, A_seg, B_seg)
        keep = (d_out >= 0.00395) & (S_off >= 0.012)
        P_keep, S_keep = P_off[keep], S_off[keep]

        def _rdp_seg(i0, i1, tol):
            if i1 - i0 < 2:
                return list(range(i0, i1 + 1))
            return [i0 + j for j in _rdp_idx(P_keep[i0:i1 + 1], tol)]

        k_c = int(np.argmin(np.hypot(P_keep[:, 0] - corner_pt[0], P_keep[:, 1] - corner_pt[1]))) if corner_pt is not None else len(P_keep) // 2
        s_step = 5
        c_l2 = max(1, k_c - 2 * s_step)
        c_l1 = max(c_l2 + 1, k_c - s_step)
        c_r1 = min(len(P_keep) - 2, k_c + s_step)
        c_r2 = min(len(P_keep) - 1, k_c + 2 * s_step)
        k_w = int(np.argmin(P_keep[:c_l2 + 1, 1]))

        tol_b = 0.00025
        while True:
            idx_left = sorted(set(_rdp_seg(0, k_w, tol_b) + _rdp_seg(k_w, c_l2, tol_b)))
            idx_right = _rdp_seg(c_r2, len(P_keep) - 1, tol_b)
            idx_b = sorted(set(idx_left + [c_l2, c_l1, k_c, c_r1, c_r2] + idx_right))
            if len(idx_b) <= 25 or tol_b > 0.003:
                break
            tol_b *= 1.15
        Pb, Sb = P_keep[idx_b], S_keep[idx_b]
        fixed_b = np.array([i == k_c or i == k_w for i in idx_b])
        nbx, nbz = _inward_miter(Pb[:, 0], Pb[:, 1], fixed_mask=fixed_b, max_scale=1.6)
        sc_w = np.clip((Sb - Sb[-1]) / 0.020, 0.0, 1.0)
        sec = [(-0.0018, -0.0005), (0.0, 0.0010), (0.0018, -0.0005)]
        for sx in (1, -1):
            for sz in (1, -1):
                for sy in (1, -1):
                    G_rim = []
                    for k in range(len(Pb)):
                        row = []
                        sw = float(sc_w[k])
                        for w_off, h_n in sec:
                            px = float(Pb[k, 0] + nbx[k] * w_off * sw)
                            pz = float(Pb[k, 1] + nbz[k] * w_off * sw)
                            py = max(mesh_y(px, pz) + h_n * sw, 0.00005)
                            row.append((sx * px, sy * py, ze + sz * pz))
                        G_rim.append(row)
                    M.grid(G_rim, m["trim_b"], "ribete_hoja", cap=False, out=(0, sy, 0))

    # Rara: 75 mm bevelled RuneStar relief + thin raised gold ring placed on real mesh surface
    if p["ornament"]:
        xc, orn_size = 0.126, 0.075
        tol = 0.0014
        while True:
            R = [
                r for r in ak.contours(p["ornament"], orn_size, tol)
                if abs((r[:, 0] * np.roll(r[:, 1], -1) - r[:, 1] * np.roll(r[:, 0], -1)).sum() / 2.0) > 1.5e-5
            ]
            Q = ak.Mesh()
            ak.relief(
                Q, R,
                lambda x, v, h: (xc + x, mesh_y(xc + x, v) + h, ze + v),
                m["trim_b"], "grabado", 0.00075, 0.00035, dome=0.00025, dome_w=0.005, sink=0.0005,
            )
            if sum(len(f) - 2 for f in Q.f) <= 155 or tol > 0.005:
                break
            tol *= 1.2

        r_mid = 0.0415
        ring_segs = 28
        ang = np.arange(ring_segs) / ring_segs * 2.0 * math.pi
        sec_r = [(-0.0010, -0.0005), (0.0, 0.0010), (0.0010, -0.0005)]
        for sx in (1, -1):
            for sy in (1, -1):
                ak.relief(
                    M, R,
                    lambda x, v, h, sx=sx, sy=sy: (sx * (xc + x), sy * (mesh_y(xc + x, v) + h), ze + v),
                    m["trim_b"], "grabado", 0.00075, 0.00035, dome=0.00025, dome_w=0.005, sink=0.0005,
                )
                G_ring = []
                for dr, hr in sec_r:
                    r_cur = r_mid + dr
                    row = []
                    for a in ang:
                        px = xc + r_cur * math.cos(a)
                        pz = r_cur * math.sin(a)
                        py = mesh_y(px, pz) + hr
                        row.append((sx * px, sy * py, ze + pz))
                    G_ring.append(row)
                M.grid(G_ring, m["trim_b"], "aro_grabado", closed=True, cap=False, out=(0, sy, 0))


# ------------------------------------------------------------------ leather grip wraps & metal rings

def _ring(M, z, radii, h, thick, mat_body, mat_edge, name):
    """Sculpted ferrule ring hugging the oval haft (16 segs matching haft; inner chords never cross haft)."""
    hh = h / 2.0
    rx_b, ry_b = radii(z - hh)
    rx_t, ry_t = radii(z + hh)
    rx = float(max(rx_b, rx_t))
    ry = float(max(ry_b, ry_t))
    rx_in = float(min(rx_b, rx_t)) - 0.0015
    r_out = rx + thick
    prof = [
        (rx_in, -hh),
        (r_out, -hh * 0.50),
        (r_out, hh * 0.50),
        (rx_in, hh),
    ]
    _ring_grid(M, (0, 0, z), prof, HAFT_SEGS, [mat_edge, mat_body, mat_edge], name, sy=ry / rx, cap=False)


def _strap_profile(t):
    """Smooth rounded leather strap profile in [0, 1] with a narrow valley at t = 0."""
    return np.sin(math.pi * t) ** 0.70


def _staggered_grip(M, radii, z_bot, z_top, pitch, n_int, n_cols, mat, name):
    """Smooth alternating-row lathe-like grip around the haft, ending flat 4 mm inside the rings."""
    z_start = z_bot + 0.0025
    z_end = z_top - 0.0025
    zs = np.linspace(z_start, z_end, n_int + 1)
    rx_z, ry_z = radii(zs)
    fade = np.clip((zs - z_start) / 0.0040, 0.0, 1.0) * np.clip((z_end - zs) / 0.0040, 0.0, 1.0)

    verts = []
    uv_row = []
    circ = math.pi * (float(rx_z.mean()) + float(ry_z.mean()))
    for i, z in enumerate(zs):
        shift = 0.5 * (i % 2)
        u_col = np.arange(n_cols, dtype=float) + shift
        th = u_col / n_cols * 2.0 * math.pi
        t = ((z - z_start) / pitch - th / (2.0 * math.pi)) % 1.0
        prof = _strap_profile(t) * fade[i]
        if i == 0 or i == n_int:
            prof = np.zeros(n_cols)
        off = 0.0016 + 0.0012 * prof
        vx = (rx_z[i] + off) * np.cos(th)
        vy = (ry_z[i] + off) * np.sin(th)
        for j in range(n_cols):
            verts.append((float(vx[j]), float(vy[j]), float(z)))
        uv_row.append((u_col / n_cols * circ, float(z)))

    faces, uvs = [], []

    def uv_pt(r, c_idx, wrap=False):
        u_arr, zv = uv_row[r]
        u_val = float(u_arr[0] + circ) if wrap else float(u_arr[c_idx])
        return (u_val, zv)

    for i in range(n_int):
        even = (i % 2) == 0
        for j in range(n_cols):
            jn = (j + 1) % n_cols
            wrap = jn == 0
            a, b = i * n_cols + j, i * n_cols + jn
            c, d = (i + 1) * n_cols + j, (i + 1) * n_cols + jn
            if even:
                faces.append([a, b, c])
                uvs.append([uv_pt(i, j), uv_pt(i, jn, wrap), uv_pt(i + 1, j)])
                faces.append([b, d, c])
                uvs.append([uv_pt(i, jn, wrap), uv_pt(i + 1, jn, wrap), uv_pt(i + 1, j)])
            else:
                faces.append([a, b, d])
                uvs.append([uv_pt(i, j), uv_pt(i, jn, wrap), uv_pt(i + 1, jn, wrap)])
                faces.append([a, d, c])
                uvs.append([uv_pt(i, j), uv_pt(i + 1, jn, wrap), uv_pt(i + 1, j)])

    M.faces(verts, faces, [mat] * len(faces), uvs, name)


def _smooth_quad_grip(M, radii, z_bot, z_top, pitch, n_int, n_cols, mat, name):
    """Unstaggered quad grip whose (a, d) diagonal follows the helix, with narrow 1.4 mm valleys and flat strap crown."""
    z_start = z_bot + 0.0025
    z_end = z_top - 0.0025
    zs = np.linspace(z_start, z_end, n_int + 1)
    rx_z, ry_z = radii(zs)
    fade = np.clip((zs - z_start) / 0.0040, 0.0, 1.0) * np.clip((z_end - zs) / 0.0040, 0.0, 1.0)

    verts = []
    uv_row = []
    circ = math.pi * (float(rx_z.mean()) + float(ry_z.mean()))
    norm_k = 1.0 - math.exp(-(0.5 / 0.145) ** 2)
    u_col = np.arange(n_cols, dtype=float)
    th = u_col / n_cols * 2.0 * math.pi
    cs, sn = np.cos(th), np.sin(th)
    for i, z in enumerate(zs):
        t = ((z - z_start) / pitch - th / (2.0 * math.pi)) % 1.0
        d = np.minimum(t, 1.0 - t)
        prof = ((1.0 - np.exp(-(d / 0.145) ** 2)) / norm_k) * fade[i]
        if i == 0 or i == n_int:
            prof = np.zeros(n_cols)
        off = 0.0014 + 0.0014 * prof
        vx = (rx_z[i] + off) * cs
        vy = (ry_z[i] + off) * sn
        for j in range(n_cols):
            verts.append((float(vx[j]), float(vy[j]), float(z)))
        uv_row.append((u_col / n_cols * circ, float(z)))

    faces, uvs = [], []

    def uv_pt(r, c_idx, wrap=False):
        u_arr, zv = uv_row[r]
        u_val = float(u_arr[0] + circ) if wrap else float(u_arr[c_idx])
        return (u_val, zv)

    for i in range(n_int):
        for j in range(n_cols):
            jn = (j + 1) % n_cols
            wrap = jn == 0
            a, b = i * n_cols + j, i * n_cols + jn
            c, d = (i + 1) * n_cols + j, (i + 1) * n_cols + jn
            faces.append([a, b, d, c])
            uvs.append([uv_pt(i, j), uv_pt(i, jn, wrap), uv_pt(i + 1, jn, wrap), uv_pt(i + 1, j)])

    M.faces(verts, faces, [mat] * len(faces), uvs, name)


def _valley_wire(M, radii, z_bot, z_top, pitch, mat, name):
    """Continuous 5-sided 0.9 mm wire tube following the grip valley at 20 pts/turn."""
    z_start = z_bot + 0.0025
    z_end = z_top - 0.0025
    turns = (z_end - z_start) / pitch
    n_segs = min(max(int(round(turns * 20)), 20), 68)
    z_w = np.linspace(z_start, z_end, n_segs + 1)
    ang = 2.0 * math.pi * (z_w - z_start) / pitch
    rx_w, ry_w = radii(z_w)
    tuck = 1.0 - np.clip((z_w - z_start) / 0.0030, 0.0, 1.0) * np.clip((z_end - z_w) / 0.0030, 0.0, 1.0)
    h_w = 0.0016 + 0.0004 - 0.0005 * tuck
    cs, sn = np.cos(ang), np.sin(ang)
    P = np.stack([(rx_w + h_w) * cs, (ry_w + h_w) * sn, z_w], axis=1)
    T = np.gradient(P, axis=0)
    T /= np.linalg.norm(T, axis=1, keepdims=True)
    R_dir = np.stack([cs / np.maximum(rx_w, 1e-4), sn / np.maximum(ry_w, 1e-4), np.zeros_like(ang)], axis=1)
    B = np.cross(T, R_dir)
    B /= np.linalg.norm(B, axis=1, keepdims=True)
    N = np.cross(B, T)
    N /= np.linalg.norm(N, axis=1, keepdims=True)
    t = np.arange(5) / 5.0 * 2.0 * math.pi
    G = P[:, None, :] + 0.0009 * (np.cos(t)[None, :, None] * N[:, None, :] + np.sin(t)[None, :, None] * B[:, None, :])
    M.grid(G, mat, name, closed=True, cap=False)


def wraps(M, rng, p, radii):
    """Leather grips ending 4 mm inside rings (Rara staggered + wire; Comun 16-col smooth quad helix); returns (hand1, hand2)."""
    m = p["mats"]
    mat_ring = m["trim"] if p["rara"] else m["metal"]
    mat_ring_e = m["trim_b"] if p["rara"] else m["edge"]
    L = p["grip_len"]

    for idx, zc in enumerate((p["hand1_z"], p["hand2_z"])):
        z_top = zc + L / 2.0
        z_bot = zc - L / 2.0

        if p["grip_kind"] == "alambre":
            pitch = 0.047
            _staggered_grip(M, radii, z_bot, z_top, pitch, 24, 12, m["cuero"], "empunadura_%d" % (idx + 1))
            _valley_wire(M, radii, z_bot, z_top, pitch, m["alambre"], "alambre_%d" % (idx + 1))
        else:
            pitch = 0.022
            _smooth_quad_grip(M, radii, z_bot, z_top, pitch, 31, HAFT_SEGS, m["cuero"], "empunadura_%d" % (idx + 1))

        for z_fer in (z_top, z_bot):
            _ring(M, z_fer, radii, 0.013, 0.0028, mat_ring, mat_ring_e, "virola")

    z_mid_ring = (p["hand1_z"] + p["hand2_z"]) * 0.5
    _ring(M, z_mid_ring, radii, 0.014 if p["rara"] else 0.011, 0.0026, mat_ring, mat_ring_e, "anillo_astil")

    return (0.0, 0.0, p["hand1_z"]), (0.0, 0.0, p["hand2_z"])


# ------------------------------------------------------------------ butt cap & pommel

def butt(M, p, radii):
    """Butt ferrule and domed cap (Comun, 16-seg aligned) or lobed teardrop pommel + bezel gems + ring (Rara)."""
    m = p["mats"]
    z_top = p["butt_h"]
    rx_t, ry_t = radii(z_top)
    rx_t, ry_t = float(rx_t), float(ry_t)
    mat_b = m["trim"] if p["rara"] else m["metal"]
    mat_e = m["trim_b"] if p["rara"] else m["edge"]

    if p["butt_kind"] == "pomo_gema":
        # 16-seg ferrule matching haft cleanly
        rx_b, ry_b = radii(0.052)
        rx_f = float(max(rx_t, rx_b))
        ry_f = float(max(ry_t, ry_b))
        fer = [
            (rx_f - 0.0015, z_top + 0.004),
            (rx_f + 0.0028, z_top + 0.002),
            (rx_f + 0.0028, 0.052),
            (rx_f * 0.72, 0.046),
        ]
        _ring_grid(M, (0, 0, 0), fer, HAFT_SEGS, [mat_e, mat_b, mat_e], "virola_pomo", sy=ry_f / rx_f, cap=False)

        # 24-seg smooth lathe teardrop pommel with one waist, centred bezels + hemisphere gems
        zc = 0.0395
        pomo_prof = [
            (0.0080, 0.0240),
            (0.0148, 0.0268),
            (0.0206, 0.0306),
            (0.0235, 0.0350),
            (0.0242, 0.0395),
            (0.0228, 0.0445),
            (0.0190, 0.0492),
            (0.0164, 0.0522),
            (0.0158, 0.0544),
            (0.0162, 0.0564),
            (0.0176, 0.0582),
        ]
        ak.lathe(M, (0, 0, 0), (0, 0, 1), pomo_prof, 24, mat_b, "pomo", sy=0.72)

        # Round flat bezels + hemispherical gems centred on +Y and -Y faces
        for sd in (1, -1):
            ak.lathe(
                M, (0, sd * 0.0135, zc), (0, sd, 0),
                [(0.0096, 0.0), (0.0096, 0.0052), (0.0070, 0.0058), (0.0068, 0.0040)],
                12, [mat_b, mat_e, mat_b], "bisel_pomo", base=False,
            )
            ak.lathe(
                M, (0, sd * 0.0175, zc), (0, sd, 0),
                [(0.0071, 0.0), (0.0062, 0.0035), (0.0038, 0.0059), (0.0014, 0.0069)],
                10, m["gema"], "gema_pomo", base=False,
            )

        # Bottom boss + 16x6 forged ring centred under it, touching z = 0.000
        ak.lathe(
            M, (0, 0, 0.021), (0, 0, 1),
            [(0.0078, 0.0), (0.0078, 0.005), (0.0055, 0.008)],
            8, mat_e, "remache_pomo", base=False,
        )
        r_maj, r_tube, z_ring = 0.0102, 0.0024, 0.0126   # lowest z = 0.0000, top = 0.0252 inside boss
        ang = np.arange(16) / 16 * 2.0 * math.pi
        ak.tube(
            M,
            [(r_maj * math.cos(a), 0.0, z_ring + r_maj * math.sin(a)) for a in ang],
            r_tube, 6, mat_e, "aro_pomo", loop=True,
        )
    else:
        # Comun: 16-seg forged iron butt ferrule & cap aligned with haft (haft ends at z=0.036 inside)
        rx_b, ry_b = radii(0.036)
        rx_c = float(max(rx_t, rx_b))
        ry_c = float(max(ry_t, ry_b))
        cap = [
            (rx_c - 0.0015, z_top),
            (rx_c + 0.0026, z_top - 0.002),
            (rx_c + 0.0028, 0.035),
            (rx_c * 0.94, 0.022),
            (rx_c * 0.70, 0.011),
            (rx_c * 0.36, 0.005),
            (0.0065, 0.004),
            (0.0065, 0.0015),
            (0.0032, 0.000),
        ]
        ak.lathe(
            M, (0, 0, 0), (0, 0, 1), cap, HAFT_SEGS,
            [mat_e, mat_b, mat_b, mat_b, mat_e, mat_e, mat_e, mat_e],
            "regaton", sy=ry_c / rx_c,
        )


# ------------------------------------------------------------------ assembly, build & main

def axe(look, seed=1):
    """Build one complete double-bit battle axe Mesh and return (Mesh, hand1, hand2, params)."""
    p = params(look, seed)
    rng = np.random.default_rng(seed + 17)
    M = ak.Mesh()
    radii = haft(M, p)
    eye(M, p)
    langets(M, p, radii)
    spike(M, p)
    blade(M, p)
    hand1, hand2 = wraps(M, rng, p, radii)
    butt(M, p, radii)
    return M, hand1, hand2, p


def build():
    mats = ak.materials()
    obs, meta, ok = {}, {}, True
    for look in ("comun", "rara"):
        M, hand1, hand2, p = axe(look)
        n = "hacha_" + look
        ok &= M.check(n)
        ob = obs[n] = M.object(n, mats)
        if look == "comun":
            bm = bmesh.new()
            bm.from_mesh(ob.data)
            z_cap_min = p["z_eye"] + p["eye_h"] * 0.5 - 0.006
            for e in bm.edges:
                if len(e.link_faces) == 2:
                    if all(f.material_index == ak.CUERO for f in e.link_faces):
                        e.smooth = True
                    elif (
                        all(f.material_index == ak.HIERRO for f in e.link_faces)
                        and e.verts[0].co.z > z_cap_min
                        and e.verts[1].co.z > z_cap_min
                        and e.calc_face_angle(0) < math.radians(35.0)
                    ):
                        e.smooth = True
            bm.to_mesh(ob.data)
            bm.free()
        for ename, pos in (("mano_" + n, hand1), ("mano2_" + n, hand2)):
            e = bpy.data.objects.new(ename, None)
            e.location, e.parent = pos, ob
            bpy.context.scene.collection.objects.link(e)
        ob.data.calc_loop_triangles()
        size = np.ptp(np.array(ob.bound_box), axis=0)
        tris = len(ob.data.loop_triangles)
        meta[look] = (hand1, hand2, p, tris, size)
        print(
            "FINAL %s: %d triangulos, %.3f x %.3f x %.3f m, mano (%.3f %.3f %.3f), mano2 (%.3f %.3f %.3f)"
            % (n, tris, *size, *hand1, *hand2)
        )
    print("CONTACTO TOTAL:", "bien" if ok else "FALLA")
    return obs, meta


def main(args):
    which = [a[5:] for a in args if a.startswith("foto=")]
    px = next((int(a[3:]) for a in args if a.startswith("px=")), 600)
    os.makedirs(ak.TILES, exist_ok=True)
    bpy.ops.wm.read_factory_settings(use_empty=True)
    obs, meta = build()
    bpy.ops.wm.save_as_mainfile(filepath=os.path.join(ak.OUT, "hacha_hydrogen.blend"))
    ak.stage()

    def z(*a):
        ak.shot(*a, which, px, obs)

    for look in ("comun", "rara"):
        n = "hacha_" + look
        hand1, hand2, p, _, _ = meta[look]
        z_mid = p["total_len"] * 0.5
        ze = p["z_eye"]
        tip_x = 0.135 if look == "rara" else 0.128
        tip_z = ze + p["blade_h"] * 0.5 - 0.030
        z("hydrogen_%s_full" % look, n, (0, 0, z_mid), 16, 6, 1.6, (420, 900))
        z("hydrogen_%s_cabeza_frente" % look, n, (0, 0, ze), 0, 0, 0.56, (900, 700))
        z("hydrogen_%s_cabeza_34" % look, n, (0, 0, ze), 35, 18, 0.56, (900, 700))
        z("hydrogen_%s_cabeza_bajo" % look, n, (0, 0, ze), 35, -15, 0.56, (900, 700))
        z("hydrogen_%s_cabeza_perfil" % look, n, (0, 0, ze), 88, 4, 0.52, (600, 700))
        z("hydrogen_%s_cuerno" % look, n, (tip_x, 0, tip_z), 24, 10, 0.13, (600, 600))
        z("hydrogen_%s_agarre" % look, n, (0, 0, hand2[2]), 25, 10, 0.34, (600, 600))
        z("hydrogen_%s_pomo" % look, n, (0, 0, 0.075), 25, 10, 0.24, (600, 600))


if __name__ == "__main__":
    main(sys.argv[sys.argv.index("--") + 1:] if "--" in sys.argv else [])
