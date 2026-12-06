# Sketch sheet: Healer's Uncommon cloth set ("de Campana"), base (seed 0), variants and male set.
# Reuses helpers from boceto_comun_mago_sanador.py. Run: python herramientas/boceto_sanador_poco.py <outdir>
import math
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import (  # noqa: E402
    BRASS, HAIR_F, INK, SKIN, cr, emblem, head, mirror, poly, render, shape, sprig, sym,
)

# Canvas, grid and typography constants
CANVAS_W, CANVAS_H = 2200, 2070
COL_X0, COL_STEP, ROW_Y0, ROW_STEP = 225, 435, 100, 910
TITLE_DY, FIG_DY, CAP_DY, CAP_LINE = 28, 20, 820, 22
FOOTER_X, FOOTER_Y, FOOTER_W, FOOTER_H, FOOTER_RX = 20, 1910, 2160, 138, 10
TITLE_X, TITLE_Y, SUB_Y = 30, 44, 72
FOOTER_EMBLEM_X, FOOTER_EMBLEM_Y, FOOTER_EMBLEM_R, FOOTER_TEXT_X = 92, 1979, 44, 156
FS_TITLE, FS_SUB, FS_FIG, FS_CAP, FS_FOOT, FS_INSET, FS_INSET_SM = 28, 16, 19, 15, 16, 11.5, 10.5

# Palette constants
BG, PANEL_BG, PANEL_BORDER = "#eceae4", "#f7f4ec", "#cfc8ba"
TEXT_MAIN, TEXT_MUTED = "#2a2420", "#4a4440"
LAVENDER, LAVENDER_D, PLUM, PLUM_D = "#8f82ad", "#6c5f8a", "#5b4a6e", "#3f324e"
CREAM, CREAM_D = "#efe6d2", "#d9ccb0"
LEATHER, LEATHER_D = "#7a5233", "#4f3520"
VIAL_RED, VIAL_GREEN, VIAL_BLUE = "#b8443c", "#5f9a52", "#4f7fb8"
VIAL_COLS = (VIAL_RED, VIAL_GREEN, VIAL_BLUE, VIAL_RED, VIAL_GREEN)
SLATE, SLATE_D, ROSE, ROSE_D, SAND, SAND_D = "#5c7896", "#415770", "#a86b7a", "#7e4c58", "#b89f7d", "#8c7658"
TROUSER_GREY, TROUSER_SHADE = "#6b6f78", "#4e525a"
SKIN_SHADE, BACK_SHADE, CORK, LEAF_COL = "#c9a89a", "#d9b9a6", "#c9a77a", "#5e7d4a"

# Sizing constants
SW_MAIN, SW_MED, SW_THIN, SW_HAIR = 2.0, 1.5, 1.2, 0.8
STRAP_OUT_W, STRAP_IN_W, TRIM_W, FOLD_W = 9.0, 5.5, 3.0, 1.6
VIAL_W, VIAL_H, CORK_W, CORK_H, LOOP_W, LOOP_H = 8.0, 20.0, 4.6, 5.0, 10.0, 4.0
SATCHEL_W, SATCHEL_H, SATCHEL_FLAP_H, LEAF_LEN = 28, 32, 16, 24
EMBLEM_APRON_R, CLASP_R, BUTTON_R, BROOCH_R, RING_R = 17, 5.5, 4.0, 8.5, 8.0
EYELET_R, STUD_R, HAND_RX, HAND_RY = 1.4, 2.2, 11, 15
BOOT_CUFF_F, BOOT_CUFF_M, LACE_STEP, LACE_SPAN = 576, 596, 22, 122
INSET_X, INSET_Y, INSET_W, INSET_H = 136, 198, 92, 136

BASE_F = dict(
    cloth=LAVENDER, cloth_d=LAVENDER_D, corset="full", crop=False,
    skirt="mini", slit=False, apron="half", sleeves="puff_off",
    neck="sweetheart", bandolier="single", hood="down", cape_long=False,
)
BASE_M = dict(
    cloth=LAVENDER, cloth_d=LAVENDER_D, coat=False, gambeson=False,
    sleeves="long", harness="cross", mantle="dagged", cloak=False, vials="harness",
)


def vial(x, y, col, ang=0):
    """Draw a small glass potion vial with brass neck ring and cork."""
    return (
        f'<g transform="rotate({ang:.1f} {x:.1f} {y:.1f})">'
        f'<rect x="{x - VIAL_W / 2:.1f}" y="{y - VIAL_H / 2:.1f}" width="{VIAL_W}" height="{VIAL_H}" rx="3" '
        f'fill="{col}" stroke="{INK}" stroke-width="{SW_THIN}"/>'
        f'<rect x="{x - VIAL_W / 2:.1f}" y="{y - VIAL_H / 2:.1f}" width="{VIAL_W}" height="{LOOP_H}" '
        f'fill="{BRASS}" stroke="{INK}" stroke-width="{SW_HAIR}"/>'
        f'<rect x="{x - CORK_W / 2:.1f}" y="{y - VIAL_H / 2 - CORK_H:.1f}" width="{CORK_W}" height="{CORK_H}" '
        f'fill="{CORK}" stroke="{INK}" stroke-width="{SW_HAIR}"/></g>'
    )


def bandolier_strap(x0, y0, x1, y1, count=5, vials=True):
    """Draw a diagonal leather strap with brass loops and optional glass vials."""
    ang = math.degrees(math.atan2(y1 - y0, x1 - x0)) - 22
    out = [
        f'<path d="M{x0:.1f},{y0:.1f} L{x1:.1f},{y1:.1f}" stroke="{LEATHER_D}" stroke-width="{STRAP_OUT_W}" stroke-linecap="round"/>',
        f'<path d="M{x0:.1f},{y0:.1f} L{x1:.1f},{y1:.1f}" stroke="{LEATHER}" stroke-width="{STRAP_IN_W}" stroke-linecap="round"/>',
    ]
    if vials:
        for i in range(count):
            t = 0.22 + 0.56 * i / max(1, count - 1)
            vx, vy = x0 + (x1 - x0) * t, y0 + (y1 - y0) * t
            out.append(vial(vx, vy + 4, VIAL_COLS[i % len(VIAL_COLS)], ang * 0.35))
            out.append(f'<rect x="{vx - LOOP_W / 2:.1f}" y="{vy - 2:.1f}" width="{LOOP_W}" height="{LOOP_H}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    return "\n".join(out)


def satchel(x, y, flip=1):
    """Draw a leather herb satchel with brass buckle and Ilmara leaf sprig."""
    hw = SATCHEL_W / 2
    pts = [(x - hw, y), (x + hw, y), (x + hw + 2, y + SATCHEL_H), (x, y + SATCHEL_H + 6), (x - hw - 2, y + SATCHEL_H)]
    flap = [(x - hw - 1, y), (x + hw + 1, y), (x, y + SATCHEL_FLAP_H)]
    return (
        sprig(x + 6 * flip, y + 4, LEAF_LEN, flip, LEAF_COL)
        + shape(cr(pts, t=0.25), LEATHER, SW_MED)
        + shape(poly(flap), LEATHER_D, SW_THIN)
        + f'<rect x="{x - 3.5:.1f}" y="{y + 12:.1f}" width="7" height="6" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_HAIR}"/>'
    )


def forearm_wraps(wx, wy, ex, ey):
    """Draw cream cloth bandage wraps on both forearms with brass clasps."""
    out = []
    for s in (1, -1):
        p = [((ex - 7) * s, ey + 14), ((ex + 9) * s, ey + 12), ((wx + 8) * s, wy - 4), ((wx - 8) * s, wy - 2)]
        out.append(shape(poly(p), CREAM, SW_THIN))
        for k in range(1, 5):
            t = k / 5
            x1, y1 = (ex - 6 + (wx - ex) * t) * s, ey + 14 + (wy - 18 - ey) * t
            out.append(f'<path d="M{x1:.1f},{y1:.1f} L{(ex + 8 + (wx - ex) * t) * s:.1f},{y1 - 6:.1f}" stroke="{CREAM_D}" stroke-width="{FOLD_W}"/>')
        cx, cy = ((ex + wx) / 2 + 6) * s, (ey + wy) / 2 + 4
        out.append(f'<rect x="{cx - 3.5:.1f}" y="{cy - 4:.1f}" width="7" height="8" rx="1" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    return "\n".join(out)


def laceup_boots(boot_r, cuff_y, back=False):
    """Draw brown leather lace-up boots with cream folded cuff."""
    out = []
    for pts in (boot_r, mirror(boot_r)):
        s = 1 if pts[0][0] > 0 else -1
        out.append(shape(poly(pts), LEATHER, SW_MAIN))
        x_out, x_in = pts[0][0], pts[-1][0]
        cuff = [(x_out + 3 * s, cuff_y - 6), (x_in - 2 * s, cuff_y - 6), (x_in, cuff_y + 16), (x_out, cuff_y + 16)]
        out.append(shape(poly(cuff), CREAM, SW_MED))
        out.append(f'<path d="M{x_in:.1f},{cuff_y + 14} L{x_out:.1f},{cuff_y + 14}" stroke="{CREAM_D}" stroke-width="{SW_MAIN}"/>')
        if not back:
            xl, xr = min(x_out, x_in) + 6, max(x_out, x_in) - 6
            for y in range(cuff_y + 28, cuff_y + LACE_SPAN, LACE_STEP):
                out.append(f'<path d="M{xl:.1f},{y} L{xr:.1f},{y + 14} M{xr:.1f},{y} L{xl:.1f},{y + 14}" stroke="{CREAM}" stroke-width="{FOLD_W}"/>')
                out.append(f'<circle cx="{xl:.1f}" cy="{y}" r="{EYELET_R}" fill="{BRASS}"/><circle cx="{xr:.1f}" cy="{y}" r="{EYELET_R}" fill="{BRASS}"/>')
        else:
            mx = (x_out + x_in) / 2
            out.append(f'<path d="M{mx:.1f},{cuff_y + 16} L{mx:.1f},{cuff_y + 140}" stroke="{LEATHER_D}" stroke-width="{SW_MED}"/>')
    return "\n".join(out)


def corset(y0, y1, w0, w1, w_mid):
    """Draw brown leather underbust corset with cream X-lacing."""
    ym = (y0 + y1) / 2
    pts = [(-w0, y0), (w0, y0), (w_mid, ym), (w1, y1), (0, y1 + 6), (-w1, y1), (-w_mid, ym)]
    out = [shape(poly(pts), LEATHER, SW_MAIN)]
    for s in (1, -1):
        out.append(f'<path d="M{w0 * 0.55 * s},{y0 + 3} L{w1 * 0.5 * s},{y1 - 2}" stroke="{LEATHER_D}" stroke-width="{SW_MED}"/>')
    steps = max(2, int((y1 - y0) / 14))
    span = (y1 - y0 - 12) / steps
    for i in range(steps):
        ya = y0 + 6 + i * span
        out.append(f'<path d="M-6,{ya:.1f} L6,{ya + span - 2:.1f} M6,{ya:.1f} L-6,{ya + span - 2:.1f}" stroke="{CREAM}" stroke-width="{SW_MAIN}"/>')
    if y1 - y0 > 35:
        out.append(f'<path d="M-4,{y1 - 4} q-5,16 -10,26 M4,{y1 - 4} q5,16 10,26" stroke="{CREAM}" stroke-width="{SW_MAIN}" fill="none"/>')
    return "\n".join(out)


def apron(w0, w1, y0, y1, back=False):
    """Draw cream apron with Seven Lamps plum emblem, leaf sprig, or back bow."""
    if back:
        out = [shape(poly([(-w0, y0), (w0, y0), (w0 + 2, y0 + 12), (-w0 - 2, y0 + 12)]), CREAM, SW_MED)]
        for s in (-1, 1):
            out.append(shape(cr([(4 * s, y0 + 6), (22 * s, y0 - 6), (20 * s, y0 + 18), (4 * s, y0 + 10)]), CREAM, SW_THIN))
            out.append(shape(poly([(2 * s, y0 + 12), (10 * s, y0 + 12), (18 * s, y0 + 50), (8 * s, y0 + 54)]), CREAM_D, SW_THIN))
        return "\n".join(out)
    pts = [(-w0, y0), (w0, y0), (w1, y1), (0, y1 + 8), (-w1, y1)]
    return "\n".join([
        shape(poly(pts), CREAM, SW_MED),
        f'<path d="M{-w0 + 3},{y0 + 10} L{-w1 + 6},{y1 - 6} M{w0 - 3},{y0 + 10} L{w1 - 6},{y1 - 6}" stroke="{CREAM_D}" stroke-width="{SW_MAIN}"/>',
        f'<path d="M{-w1 + 2},{y1 - 4} L0,{y1 + 4} L{w1 - 2},{y1 - 4}" stroke="{CREAM_D}" stroke-width="{TRIM_W}" fill="none"/>',
        emblem(0, y0 + (y1 - y0) * 0.44, EMBLEM_APRON_R, PLUM, CREAM),
        sprig(-w1 * 0.45, y1 - 8, 22, 1, LEAF_COL) + sprig(w1 * 0.45, y1 - 8, 22, -1, LEAF_COL),
    ])


def woman_campana(cx, cy, v=None, back=False):
    """Draw female Campana healer figure (front or back) with seed options."""
    v = dict(BASE_F, **(v or {}))
    cloth, cloth_d = v["cloth"], v["cloth_d"]
    g = [f'<g transform="translate({cx},{cy})">']
    cap_bot, cap_w = (330, 72) if v["cape_long"] else (248, 62)
    if not back:
        g.append(shape(cr([(-46, 184), (46, 184), (cap_w, cap_bot), (0, cap_bot + 16), (-cap_w, cap_bot)], t=0.3), cloth_d, SW_MED))
    if v["hood"] == "up" and not back:
        g.append(shape(cr([(-50, 176), (-54, 110), (-34, 48), (0, 38), (34, 48), (54, 110), (50, 176)]), PLUM_D, SW_MED))
    arm_r = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
    leg_r = [(54, 400), (52, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 420)]
    for L in (arm_r, mirror(arm_r)):
        g.append(shape(cr(L), SKIN, SW_MED))
    for L in (leg_r, mirror(leg_r)):
        g.append(shape(poly(L), SKIN, SW_MED))
    g.append(shape(cr(sym([(12, 176), (58, 198), (54, 260), (42, 326), (56, 400), (38, 434), (0, 438)])), SKIN, SW_MED))
    if not back and v["crop"]:
        g.append(f'<path d="M0,352 q2,5 0,9" stroke="{SKIN_SHADE}" stroke-width="{SW_MED}" fill="none"/>')
    for s in (1, -1):
        g.append(f'<ellipse cx="{100 * s}" cy="456" rx="{HAND_RX}" ry="{HAND_RY}" fill="{SKIN}" stroke="{INK}" stroke-width="{SW_MED}"/>')
    boot_r = [(38, BOOT_CUFF_F), (42, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (8, BOOT_CUFF_F)]
    g.append(laceup_boots(boot_r, BOOT_CUFF_F, back=back))
    sk_y = 595 if v["skirt"] == "long" else 494
    if v["slit"] and not back:
        g.append(shape(cr([(-54, 372), (54, 372), (68, 480), (74, sk_y), (-10, sk_y), (-16, 450), (-48, 398)], t=0.25), cloth, SW_MAIN))
        g.append(f'<path d="M-48,398 Q-16,445 -10,{sk_y}" stroke="{CREAM}" stroke-width="{TRIM_W}" fill="none"/>')
    else:
        sk_top = 378 if v["crop"] else 354
        g.append(shape(cr(sym([(52, sk_top), (64, 435), (68, sk_y)]), t=0.25), cloth, SW_MAIN))
        g.append(f'<path d="M-67,{sk_y - 10} Q0,{sk_y + 2} 67,{sk_y - 10}" stroke="{CREAM}" stroke-width="{TRIM_W}" fill="none"/>')
    if back:
        g.append(shape(cr(sym([(16, 178), (54, 212), (52, 268), (44, 326), (52, 360)]), t=0.25), cloth, SW_MAIN))
    elif v["crop"]:
        g.append(shape(cr([(-44, 224), (-22, 214), (0, 244), (22, 214), (44, 224), (52, 266), (48, 290), (-48, 290), (-52, 266)], t=0.25), cloth, SW_MAIN))
    elif v["neck"] == "ruffle":
        g.append(shape(cr([(-52, 228), (52, 228), (50, 290), (43, 326), (52, 360), (-52, 360), (-43, 326), (-50, 290)], t=0.25), cloth, SW_MAIN))
        ruf = [(-74, 226), (-40, 216), (0, 226), (40, 216), (74, 226), (64, 254), (30, 246), (0, 258), (-30, 246), (-64, 254)]
        g.append(shape(cr(ruf, t=0.35), CREAM, SW_MED))
        g.append(f'<path d="M-64,250 Q-30,242 0,254 Q30,242 64,250" stroke="{cloth_d}" stroke-width="{SW_MAIN}" fill="none"/>')
    else:
        bod = [(-44, 224), (-22, 214), (0, 248), (22, 214), (44, 224), (52, 266), (43, 326), (52, 360), (-52, 360), (-43, 326), (-52, 266)]
        g.append(shape(cr(bod, t=0.25), cloth, SW_MAIN))
    if not back:
        g.append(f'<path d="M-40,262 Q-20,286 -4,268 M40,262 Q20,286 4,268" stroke="{cloth_d}" stroke-width="{FOLD_W}" fill="none"/>')
        if v["neck"] == "sweetheart":
            g.append(f'<path d="M-6,252 Q-9,264 -3,274 M6,252 Q9,264 3,274" stroke="{SKIN_SHADE}" stroke-width="{SW_THIN}" fill="none"/>')
    if v["sleeves"] == "puff_off":
        for s in (1, -1):
            g.append(shape(cr([(52 * s, 214), (82 * s, 218), (88 * s, 252), (72 * s, 266), (56 * s, 254)], t=0.35), cloth, SW_MAIN))
            g.append(f'<path d="M{57 * s},254 Q{72 * s},264 {86 * s},252" stroke="{CREAM}" stroke-width="{TRIM_W}" fill="none"/>')
    elif v["sleeves"] == "elbow":
        for s in (1, -1):
            g.append(shape(cr([(52 * s, 214), (74 * s, 220), (95 * s, 328), (77 * s, 332), (56 * s, 258)], t=0.25), cloth, SW_MAIN))
            g.append(shape(poly([(76 * s, 320), (96 * s, 316), (97 * s, 330), (77 * s, 334)]), CREAM, SW_THIN))
    g.append(forearm_wraps(100, 434, 86, 332))
    ap_top = 382 if v["crop"] else 354
    g.append(apron(34, 42 if v["apron"] == "long" else 40, ap_top, 575 if v["apron"] == "long" else ap_top + 108, back=back))
    if v["corset"] == "cropped":
        g.append(corset(282, 312, 50, 45, 48))
        g.append(shape(poly([(-52, 376), (52, 376), (54, 392), (-54, 392)]), LEATHER, SW_MED))
        g.append(f'<rect x="-7" y="375" width="14" height="18" fill="none" stroke="{BRASS}" stroke-width="{TRIM_W}"/>')
    else:
        g.append(corset(288, 356, 52, 48, 42))
    if v["bandolier"] == "pouch_belt":
        g.append(shape(poly([(-50, 344), (50, 344), (52, 360), (-52, 360)]), LEATHER_D, SW_MED))
        for px in (-38, -18, 18, 38):
            g.append(shape(cr([(px - 7, 352), (px + 7, 352), (px + 8, 376), (px, 382), (px - 8, 376)], t=0.2), LEATHER, SW_THIN))
            g.append(f'<circle cx="{px}" cy="364" r="{STUD_R}" fill="{BRASS}"/>')
        g.append(satchel(52, 366, 1))
    elif back:
        g.append(bandolier_strap(44, 200, -48, 352, vials=False))
        g.append(satchel(-52, 364, -1))
    else:
        g.append(bandolier_strap(-44, 200, 48, 352, count=5))
        if v["bandolier"] == "double":
            g.append(bandolier_strap(44, 200, -48, 352, count=4))
        g.append(satchel(52, 364, 1))
    if back:
        g.append(shape(cr([(-18, 178), (18, 178), (58, 194), (66, 236), (0, 250), (-66, 236), (-58, 194)], t=0.35), cloth, SW_MAIN))
        g.append(shape(cr([(-24, 178), (24, 178), (34, 214), (0, 266), (-34, 214)], t=0.3), cloth_d, SW_MED))
        g.append(shape(cr([(-44, 110), (-40, 70), (0, 52), (40, 70), (44, 110), (46, 168), (-46, 168)]), HAIR_F, SW_MED))
        g.append(shape(poly([(-11, 160), (11, 160), (12, 182), (-12, 182)]), SKIN, SW_THIN))
    else:
        g.append(shape(cr([(-48, 186), (-20, 174), (0, 182), (20, 174), (48, 186), (60, 222), (38, 228), (18, 198), (-18, 198), (-38, 228), (-60, 222)], t=0.3), cloth, SW_MED))
        g.append(f'<circle cx="0" cy="184" r="{CLASP_R}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_THIN}"/>')
        g.append(head("f", False))
        if v["hood"] == "up":
            hood_outer = [(-38, 176), (-50, 130), (-44, 62), (0, 34), (44, 62), (50, 130), (38, 176), (34, 118), (24, 72), (0, 58), (-24, 72), (-34, 118)]
            g.append(shape(cr(hood_outer, t=0.3), cloth, SW_MAIN))
            g.append(f'<path d="M-36,162 Q-42,100 0,58 Q42,100 36,162" fill="none" stroke="{CREAM}" stroke-width="{TRIM_W}"/>')
    if v.get("back_inset"):
        bx, by = INSET_X, INSET_Y
        g.append(f'<rect x="{bx - INSET_W // 2}" y="{by - INSET_H // 2}" width="{INSET_W}" height="{INSET_H}" rx="8" fill="{PANEL_BG}" stroke="{PANEL_BORDER}" stroke-width="{SW_MED}"/>')
        g.append(f'<text x="{bx}" y="{by - 50}" font-size="{FS_INSET}" font-weight="700" text-anchor="middle" fill="{TEXT_MAIN}">Espalda</text>')
        g.append(shape(cr([(bx - 22, by - 36), (bx + 22, by - 36), (bx + 20, by + 26), (bx - 20, by + 26)], t=0.2), cloth, SW_THIN))
        g.append(shape(f"M{bx},{by - 34} C{bx + 15},{by - 18} {bx + 14},{by + 8} {bx},{by + 20} C{bx - 14},{by + 8} {bx - 15},{by - 18} {bx},{by - 34} Z", SKIN, SW_THIN))
        g.append(f'<path d="M{bx},{by - 28} L{bx},{by + 16}" stroke="{BACK_SHADE}" stroke-width="{FOLD_W}"/>')
        for ly in (by - 24, by - 10, by + 4):
            g.append(f'<path d="M{bx - 8},{ly} L{bx + 8},{ly + 10} M{bx + 8},{ly} L{bx - 8},{ly + 10}" stroke="{CREAM}" stroke-width="{FOLD_W}"/>')
        g.append(f'<text x="{bx}" y="{by + 44}" font-size="{FS_INSET_SM}" text-anchor="middle" fill="{TEXT_MUTED}">abierta</text>')
        g.append(f'<text x="{bx}" y="{by + 58}" font-size="{FS_INSET_SM}" text-anchor="middle" fill="{TEXT_MUTED}">con lazado</text>')
    g.append("</g>")
    return "\n".join(g)


def man_campana(cx, cy, v=None):
    """Draw male Campana healer figure with civil grey trousers and variant options."""
    v = dict(BASE_M, **(v or {}))
    cloth, cloth_d = v["cloth"], v["cloth_d"]
    g = [f'<g transform="translate({cx},{cy})">']
    if v["cloak"]:
        g.append(shape(cr([(-78, 198), (78, 198), (104, 450), (112, 672), (0, 686), (-112, 672), (-104, 450)], t=0.25), PLUM_D, SW_MAIN))
    arm_r = [(66, 198), (84, 210), (104, 325), (112, 434), (96, 436), (88, 330), (64, 260)]
    for L in (arm_r, mirror(arm_r)):
        g.append(shape(cr(L), SKIN, SW_MED))
    for s in (1, -1):
        g.append(f'<ellipse cx="{104 * s}" cy="448" rx="{HAND_RX}" ry="{HAND_RY}" fill="{SKIN}" stroke="{INK}" stroke-width="{SW_MED}"/>')
    g.append(shape(poly([(56, 405), (46, 610), (10, 610), (2, 438), (-2, 438), (-10, 610), (-46, 610), (-56, 405)]), TROUSER_GREY, SW_MAIN))
    for s in (1, -1):
        g.append(f'<path d="M{28 * s},440 L{26 * s},596" stroke="{TROUSER_SHADE}" stroke-width="{FOLD_W}"/>')
    g.append(laceup_boots([(46, BOOT_CUFF_M), (48, 650), (34, 742), (48, 772), (6, 774), (8, 742), (10, 650), (10, BOOT_CUFF_M)], BOOT_CUFF_M))
    if v["sleeves"] == "rolled":
        for s in (1, -1):
            g.append(shape(cr([(66 * s, 198), (86 * s, 210), (103 * s, 322), (83 * s, 326), (62 * s, 258)], t=0.25), cloth, SW_MAIN))
            g.append(shape(poly([(82 * s, 314), (104 * s, 310), (105 * s, 324), (83 * s, 328)]), CREAM, SW_THIN))
    else:
        sl_col = PLUM if v["coat"] else cloth
        for s in (1, -1):
            g.append(shape(cr([(66 * s, 198), (94 * s, 295), (110 * s, 412), (84 * s, 416), (76 * s, 325), (62 * s, 258)], t=0.25), sl_col, SW_MAIN))
            g.append(shape(poly([(84 * s, 402), (110 * s, 398), (112 * s, 414), (84 * s, 418)]), CREAM, SW_THIN))
    g.append(forearm_wraps(104, 430, 93, 326))
    hem_y = 636 if v["coat"] else 586
    t_col, t_shade = (PLUM, PLUM_D) if v["coat"] else (cloth, cloth_d)
    g.append(shape(cr(sym([(18, 174), (72, 200), (64, 255), (56, 336), (62, 405), (72, hem_y)]), t=0.25), t_col, SW_MAIN))
    g.append(shape(poly([(0, 396), (26, hem_y + 2), (-26, hem_y + 2)]), TROUSER_GREY, SW_MED))
    for s in (1, -1):
        g.append(f'<path d="M0,396 L{26 * s},{hem_y} L{72 * s},{hem_y}" stroke="{CREAM}" stroke-width="{TRIM_W}" fill="none"/>')
        g.append(f'<path d="M{42 * s},430 Q{50 * s},510 {56 * s},{hem_y - 16}" stroke="{t_shade}" stroke-width="{FOLD_W}" fill="none"/>')
    if v["coat"]:
        g.append(shape(poly([(-20, 158), (20, 158), (22, 180), (-22, 180)]), PLUM_D, SW_MED))
        g.append(f'<path d="M0,180 L0,350" stroke="{PLUM_D}" stroke-width="{SW_MAIN}"/>')
        for by in range(194, 344, 26):
            g.append(f'<circle cx="0" cy="{by}" r="{BUTTON_R}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    if v["gambeson"]:
        g.append(shape(cr(sym([(22, 176), (64, 198), (58, 258), (54, 336), (58, 388), (12, 392)]), t=0.25), CREAM, SW_MAIN))
        for q in range(-36, 48, 18):
            g.append(f'<path d="M{q},196 L{q + 26},370 M{q + 26},196 L{q},370" stroke="{CREAM_D}" stroke-width="{SW_THIN}"/>')
        for by in (228, 268, 308):
            g.append(shape(poly([(-18, by), (18, by), (18, by + 9), (-18, by + 9)]), LEATHER, SW_THIN))
            g.append(f'<rect x="-4" y="{by - 1}" width="8" height="11" fill="none" stroke="{BRASS}" stroke-width="{SW_MAIN}"/>')
    g.append(apron(28, 32, 348, 520 if v["coat"] else 532))
    g.append(shape(poly([(-58, 340), (58, 340), (60, 358), (-60, 358)]), LEATHER, SW_MED))
    g.append(f'<rect x="-8" y="338" width="16" height="22" fill="none" stroke="{BRASS}" stroke-width="{TRIM_W}"/>')
    if v["vials"] == "rack":
        for px in (-44, -24):
            g.append(shape(cr([(px - 8, 350), (px + 8, 350), (px + 9, 378), (px, 384), (px - 9, 378)], t=0.2), LEATHER_D, SW_THIN))
        g.append(shape(poly([(16, 348), (62, 348), (62, 362), (16, 362)]), LEATHER_D, SW_THIN))
        for i in range(4):
            g.append(vial(22 + i * 11, 360, VIAL_COLS[i]))
    else:
        g.append(satchel(60, 364, 1))
    if v["harness"] == "cross":
        g.append(bandolier_strap(-52, 198, 50, 344, count=3))
        g.append(bandolier_strap(52, 198, -50, 344, count=2))
        g.append(f'<circle cx="0" cy="272" r="{RING_R}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_THIN}"/>')
    elif v["harness"] == "bandolier":
        g.append(bandolier_strap(-50, 198, 52, 344, count=5))
    if v["mantle"] == "dagged":
        dag_r = [(18, 170), (70, 196), (92, 246), (76, 266), (56, 244), (38, 274), (18, 250), (0, 272)]
        g.append(shape(cr(sym(dag_r), t=0.3), cloth_d, SW_MAIN))
        g.append(f'<circle cx="0" cy="186" r="{CLASP_R}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_THIN}"/>')
    if v["cloak"]:
        for s in (1, -1):
            g.append(shape(cr([(18 * s, 174), (78 * s, 198), (104 * s, 450), (112 * s, 672), (72 * s, 672), (62 * s, 420), (42 * s, 260)], t=0.25), PLUM, SW_MAIN))
        g.append(shape(cr([(-48, 186), (0, 174), (48, 186), (34, 214), (0, 220), (-34, 214)], t=0.3), PLUM_D, SW_MED))
        g.append(f'<circle cx="0" cy="188" r="{BROOCH_R}" fill="{BRASS}" stroke="{INK}" stroke-width="{SW_MED}"/>')
        g.append(f'<circle cx="0" cy="188" r="3.5" fill="{CREAM}"/>')
    g.append(head("m", False))
    g.append("</g>")
    return "\n".join(g)


FIGS = [
    ("f", "semilla 0 (base)", {},
     ["Vestido lavanda a medio muslo, corsé con lazado,", "delantal crema, bandolera con 5 viales, vendas y botas"]),
    ("f", "La misma base, de espalda", {"back": True},
     ["Capelina con capucha caída, lazado trasero", "del corsé y lazo del delantal sobre el vestido"]),
    ("f", "Corsé abierto", dict(cloth=SLATE, cloth_d=SLATE_D, corset="cropped", crop=True),
     ["Tela azul pizarra, top y corsé cortos bajo el busto,", "abdomen al aire y minifalda de tiro bajo"]),
    ("f", "Delantal largo", dict(cloth=ROSE, cloth_d=ROSE_D, skirt="long", slit=True, apron="long", sleeves="elbow"),
     ["Tela rosa, delantal a la rodilla sobre falda con", "abertura alta al muslo derecho, mangas al codo"]),
    ("f", "Hombros al aire", dict(cloth=SAND, cloth_d=SAND_D, neck="ruffle", sleeves="none", bandolier="pouch_belt", back_inset=True),
     ["Tela arena, volante sin hombros, cinto de bolsas", "y espalda abierta con lazado (ver detalle)"]),
    ("m", "Sanador · base", {},
     ["Túnica lavanda abierta sobre pantalón gris civil,", "delantal-tabardo, arnés con viales, capa en puntas"]),
    ("m", "Hábito de campaña", dict(coat=True, mantle=None, harness="bandolier"),
     ["Abrigo largo ciruela con cuello alto y botones", "de latón, delantal encima y bandolera de viales"]),
    ("m", "Chaleco acolchado", dict(gambeson=True, sleeves="rolled", mantle=None, harness=None, vials="rack"),
     ["Gambesón crema sobre túnica, mangas arremangadas,", "antebrazos vendados y porta-viales en el cinto"]),
    ("m", "Capa de viaje", dict(cloak=True, mantle=None, harness=None),
     ["Capa larga ciruela con capucha y broche de latón", "abierta sobre la túnica base, con bolsa de hierbas"]),
    ("f", "Capucha alzada", dict(hood="up", cape_long=True, bandolier="double"),
     ["Base femenina con capucha alzada, capelina larga", "a media espalda y viales cruzados a ambos lados"]),
]


def build(out_svg):
    """Build the SVG sketch sheet and write it to out_svg."""
    s = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{CANVAS_W}" height="{CANVAS_H}" '
        f'viewBox="0 0 {CANVAS_W} {CANVAS_H}" font-family="Segoe UI, Arial">',
        f'<rect width="{CANVAS_W}" height="{CANVAS_H}" fill="{BG}"/>',
        f'<text x="{TITLE_X}" y="{TITLE_Y}" font-size="{FS_TITLE}" font-weight="700" fill="{TEXT_MAIN}">'
        'Boceto · Sanador Poco común «de Campaña»: base y otras semillas</text>',
        f'<text x="{TITLE_X}" y="{SUB_Y}" font-size="{FS_SUB}" fill="{TEXT_MUTED}">'
        'Hermana de campaña del Templo: lavanda y crema, cuero marrón y latón. Corsé con lazado, '
        'delantal con las Siete Lámparas, viales en bandolera, vendas en los antebrazos. Sin ropa civil.</text>',
    ]
    for k, (sex, title, opts, lines) in enumerate(FIGS):
        row, col = divmod(k, 5)
        cx, top = COL_X0 + col * COL_STEP, ROW_Y0 + row * ROW_STEP
        s.append(f'<text x="{cx}" y="{top + TITLE_DY}" font-size="{FS_FIG}" font-weight="700" text-anchor="middle" fill="{TEXT_MAIN}">{title}</text>')
        if sex == "f":
            opts_f = dict(opts)
            s.append(woman_campana(cx, top + FIG_DY, opts_f, back=opts_f.pop("back", False)))
        else:
            s.append(man_campana(cx, top + FIG_DY, opts))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top + CAP_DY + j * CAP_LINE}" font-size="{FS_CAP}" text-anchor="middle" fill="{TEXT_MAIN}">{t}</text>')
    s.append(f'<rect x="{FOOTER_X}" y="{FOOTER_Y}" width="{FOOTER_W}" height="{FOOTER_H}" rx="{FOOTER_RX}" fill="{PANEL_BG}" stroke="{PANEL_BORDER}"/>')
    s.append(emblem(FOOTER_EMBLEM_X, FOOTER_EMBLEM_Y, FOOTER_EMBLEM_R, PLUM, CREAM))
    s.append(
        f'<text x="{FOOTER_TEXT_X}" y="{FOOTER_EMBLEM_Y + 6}" font-size="{FS_FOOT}" font-weight="600" fill="{TEXT_MAIN}">'
        'Poco común: más cuero y latón que el Común, menos oro que el Raro; la Custodia blanca y oro queda para el Raro</text>'
    )
    s.append('</svg>')
    with open(out_svg, "w", encoding="utf-8") as fh:
        fh.write("\n".join(s))
    return CANVAS_W, CANVAS_H


if __name__ == "__main__":
    d = sys.argv[1]
    svg = os.path.abspath(os.path.join(d, "sanador_poco_comun.svg"))
    render(svg, *build(svg), svg.replace(".svg", ".png"))
