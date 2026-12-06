# Sketch sheet: Healer's Uncommon cloth set, two temple approaches (A "del Peregrino", B "de la Vigilia").
# Reuses helpers from boceto_comun_mago_sanador.py. Run: python herramientas/boceto_sanador_poco2.py <outdir>
import os
import sys

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import (  # noqa: E402
    HAIR_F, INK, SKIN, cr, emblem, head, mirror, poly, render, shape, sprig, sym,
)

# Canvas, grid and typography constants
CANVAS_W, CANVAS_H = 2200, 2064
COL_X0, COL_STEP, ROW_Y0, ROW_STEP = 225, 435, 128, 920
TITLE_DY, FIG_DY, CAP_DY, CAP_LINE = 28, 24, 818, 22
TITLE_X, TITLE_Y, SUB_Y = 30, 44, 72
DIVIDER_X, DIVIDER_W, ROW_A_LBL_Y, ROW_B_LBL_Y, DIV_A_Y, DIV_B_Y = 20, 2160, 114, 1018, 92, 994
FOOTER_X, FOOTER_Y, FOOTER_W, FOOTER_H, FOOTER_RX = 20, 1916, 2160, 124, 10
FOOTER_EMBLEM_X, FOOTER_EMBLEM_Y, FOOTER_EMBLEM_R, FOOTER_TEXT_X = 92, 1978, 42, 156
FS_TITLE, FS_SUB, FS_ROW, FS_FIG, FS_CAP, FS_FOOT = 28, 16, 17, 19, 15, 16

# Palette constants
BG, PANEL_BG, PANEL_BORDER = "#eceae4", "#f7f4ec", "#cfc8ba"
TEXT_MAIN, TEXT_MUTED = "#2a2420", "#4a4440"
SKY, SKY_D, DEEP_BLUE, DEEP_BLUE_D = "#7fa6c9", "#5a80a4", "#3f5f86", "#2b4361"
WHITE_A, WHITE_AD, LEATHER_A, LEATHER_AD = "#f4f1ea", "#d9d3c5", "#7a5233", "#4f3520"
WINE, WINE_D, TEAL, TEAL_D = "#7a2e3a", "#551e27", "#2f6f73", "#1f4d50"
WHITE_B, LACE, SILVER, SILVER_D, SILVER_HI = "#f6f3ec", "#e4ddcc", "#c9ccd2", "#8d939e", "#eaedf2"
BOOT_VIGIL, BOOT_VIGIL_D = "#3f3235", "#292022"
TROUSER_GREY, TROUSER_SHADE = "#6b6f78", "#4e525a"
SKIN_SHADE, LEAF_COL, SMOKE_COL = "#c9a89a", "#5e7d4a", "#d6d3cb"

# Sizing constants
SW_MAIN, SW_MED, SW_THIN, SW_HAIR, SW_TRIM, SW_FOLD = 2.0, 1.5, 1.2, 0.8, 3.0, 1.6
BUTTON_R, CLASP_R, BROOCH_R, POM_R, HAND_RX, HAND_RY = 3.4, 5.0, 8.0, 6.5, 11, 15
EMBLEM_STOLE_R, EMBLEM_BOOK_R, EMBLEM_RING_PAD, CENSER_R, LACE_R = 10.0, 6.0, 1.5, 11.5, 5.5
BOOT_KNEE_F, BOOT_KNEE_M, BUCKLE_DY = 586, 594, 52
HEM_MID_F, HEM_SHORT_F, HEM_CASSOCK_F, HEM_KNEE_F, HEM_TUN_M, HEM_CASSOCK_M = 494, 454, 562, 592, 636, 742
STOLE_W_F, STOLE_W_M, STOLE_FRINGE_L, STOLE_STEP = 14, 16, 10, 4
POUCH_W, POUCH_H, POUCH_FLAP_H, SCROLL_R, STAFF_W = 24, 28, 13, 7.5, 7.0
STAFF_X, STAFF_TOP_Y, STAFF_BOT_Y, BOOK_W, BOOK_H = -128, 146, 766, 24, 32
SLIT_HIP_Y, SLIT_START_F, COLLAR_TOP_Y, COLLAR_BOT_Y, SURP_Y_F, SURP_Y_M = 396, 456, 160, 178, 376, 382
DIAMOND_TOP_Y, DIAMOND_MID_Y, DIAMOND_BOT_Y, DIAMOND_HW = 234, 278, 322, 18
BELT_Y_F, BELT_Y_M, BELT_H = 320, 330, 16

BASE_A = dict(cloth=SKY, cloth_d=SKY_D, short=False, hood=False, rolled=False, cloak=False, staff=False, back=False)
BASE_B = dict(cloth=WINE, cloth_d=WINE_D, surplice_sleeves="wide", side_open=False, knee=False, cape=False, book=False, back=False)


def silver_emblem(x, y, r, bg=WHITE_A):
    """Draw the Seven Lamps emblem in silver with crisp contrast."""
    return (
        f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r + EMBLEM_RING_PAD:.1f}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>'
        + emblem(x, y, r, SILVER_D, bg)
    )


def silver_buttons(x, y0, y1, step=22, r=BUTTON_R):
    """Draw a vertical line of small silver buttons."""
    out = []
    for y in range(int(y0), int(y1) + 1, int(step)):
        out.append(f'<circle cx="{x:.1f}" cy="{y:.1f}" r="{r}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
        out.append(f'<circle cx="{x - r * 0.25:.1f}" cy="{y - r * 0.25:.1f}" r="{r * 0.35:.1f}" fill="{SILVER_HI}"/>')
    return "\n".join(out)


def knee_boots(boot_r, cuff_y, col, col_d, back=False):
    """Draw knee boots with turned cuff and silver buckle strap."""
    out = []
    for pts in (boot_r, mirror(boot_r)):
        s = 1 if pts[0][0] > 0 else -1
        out.append(shape(poly(pts), col, SW_MAIN))
        x_out, x_in = pts[0][0], pts[-1][0]
        cuff = [(x_out + 3 * s, cuff_y - 6), (x_in - 2 * s, cuff_y - 6), (x_in, cuff_y + 14), (x_out, cuff_y + 14)]
        out.append(shape(poly(cuff), col_d, SW_MED))
        yb = cuff_y + BUCKLE_DY
        if not back:
            xl, xr = min(x_out, x_in) - 1, max(x_out, x_in) + 1
            out.append(f'<rect x="{xl:.1f}" y="{yb}" width="{xr - xl:.1f}" height="6" fill="{col_d}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
            out.append(f'<rect x="{(xl + xr) / 2 - 4:.1f}" y="{yb - 1}" width="8" height="8" fill="none" stroke="{SILVER}" stroke-width="{SW_MED}"/>')
        else:
            mx = (x_out + x_in) / 2
            out.append(f'<path d="M{mx:.1f},{cuff_y + 14} L{mx:.1f},{cuff_y + 150}" stroke="{col_d}" stroke-width="{SW_MED}"/>')
    return "\n".join(out)


def female_base_body(boot_col, boot_col_d, back=False):
    """Draw shared female bare arms, legs, hands and knee boots."""
    out = []
    arm_r = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
    leg_r = [(54, 400), (52, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 420)]
    for pts in (arm_r, mirror(arm_r)):
        out.append(shape(cr(pts), SKIN, SW_MED))
    for pts in (leg_r, mirror(leg_r)):
        out.append(shape(poly(pts), SKIN, SW_MED))
    for s in (1, -1):
        out.append(f'<ellipse cx="{100 * s}" cy="456" rx="{HAND_RX}" ry="{HAND_RY}" fill="{SKIN}" stroke="{INK}" stroke-width="{SW_MED}"/>')
    boot_r = [(38, BOOT_KNEE_F), (42, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (9, BOOT_KNEE_F)]
    out.append(knee_boots(boot_r, BOOT_KNEE_F, boot_col, boot_col_d, back=back))
    return "\n".join(out)


def back_head_neatly():
    """Draw back of female head with gathered braid so nape and stole show."""
    return "\n".join([
        shape(poly([(-11, 148), (11, 148), (12, 182), (-12, 182)]), SKIN, SW_THIN),
        shape(cr([(-42, 108), (-38, 68), (0, 52), (38, 68), (42, 108), (34, 146), (0, 154), (-34, 146)]), HAIR_F, SW_MED),
        shape(cr([(-14, 138), (14, 138), (16, 158), (0, 166), (-16, 158)], t=0.4), HAIR_F, SW_THIN),
        shape(cr([(-8, 160), (8, 160), (7, 198), (0, 206), (-7, 198)], t=0.3), HAIR_F, SW_THIN),
    ])


def stole_tails(y0, yb, w, col, x_off, dashed=False):
    """Draw vertical white stole ends with silver Seven Lamps emblems and fringe."""
    out = []
    for s in (1, -1):
        x0, x1 = x_off * s, (x_off + w) * s
        out.append(shape(poly([(x0, y0), (x1 - 2 * s, y0), (x1, yb), (x0 - 2 * s, yb)]), col, SW_MED))
        mx = (x1 + x0 - 2 * s) / 2
        if dashed:
            out.append(f'<path d="M{mx:.1f},{y0 + 10} L{mx:.1f},{yb - 34}" stroke="{SILVER_D}" stroke-width="{SW_HAIR}" stroke-dasharray="5 4"/>')
        out.append(silver_emblem(mx, yb - 18, EMBLEM_STOLE_R, col))
        for k in range(4):
            fx = min(x1, x0 - 2 * s) + 2 + k * STOLE_STEP
            out.append(f'<line x1="{fx:.1f}" y1="{yb}" x2="{fx:.1f}" y2="{yb + STOLE_FRINGE_L}" stroke="{col}" stroke-width="{SW_MED}"/>')
    return "\n".join(out)


def stole_nape(col):
    """Draw white stole band passing behind the neck."""
    return shape(cr([(-22, 174), (0, 166), (22, 174), (20, 188), (0, 183), (-20, 188)], t=0.3), col, SW_MED)


def stole_straight(yb, w=STOLE_W_F, col=WHITE_A, x_off=21, back=False):
    """Draw straight white stole (or nape wrap in back)."""
    if back:
        return stole_nape(col) + shape(poly([(-11, 182), (0, 186), (11, 182), (14, 212), (4, 218), (0, 202), (-4, 218), (-14, 212)]), col, SW_THIN)
    return stole_tails(176, yb, w, col, x_off, dashed=True)


def stole_crossed(yb, w=STOLE_W_F, col=WHITE_B, waist_y=326, back=False):
    """Draw white stole crossed on the chest and hanging below the waist."""
    if back:
        return stole_nape(col) + stole_tails(SURP_Y_F, yb, w, col, 26)
    out = [shape(poly([(16 * s, 176), (28 * s, 178), (-24 * s, waist_y), (-36 * s, waist_y)]), col, SW_MED) for s in (1, -1)]
    out.append(f'<circle cx="0" cy="286" r="{CLASP_R}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    out.append(stole_tails(waist_y, yb, w, col, 24))
    return "\n".join(out)


def pouch_and_scroll(belt_y, x_hip, back=False):
    """Draw leather medicine pouch and cylindrical scroll case on opposite hips."""
    s_p = -1 if back else 1
    s_s = -s_p
    px, py, hw = (x_hip + 4) * s_p, belt_y + 16, POUCH_W / 2
    sx, sy = (x_hip + 6) * s_s, belt_y + 18
    return "\n".join([
        sprig(px + 5 * s_p, py + 4, 20, s_p, LEAF_COL),
        shape(cr([(px - hw, py), (px + hw, py), (px + hw + 2, py + POUCH_H), (px, py + POUCH_H + 5), (px - hw - 2, py + POUCH_H)], t=0.25), LEATHER_A, SW_MED),
        shape(poly([(px - hw - 1, py), (px + hw + 1, py), (px, py + POUCH_FLAP_H)]), LEATHER_AD, SW_THIN),
        f'<circle cx="{px}" cy="{py + 12}" r="2.6" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>',
        f'<g transform="rotate({14 * s_s} {sx} {sy + 24})">',
        f'<rect x="{sx - SCROLL_R}" y="{sy}" width="{SCROLL_R * 2}" height="52" rx="3" fill="{LEATHER_A}" stroke="{INK}" stroke-width="{SW_MED}"/>',
        f'<rect x="{sx - SCROLL_R - 1}" y="{sy}" width="{SCROLL_R * 2 + 2}" height="8" rx="2" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>',
        f'<rect x="{sx - SCROLL_R - 1}" y="{sy + 44}" width="{SCROLL_R * 2 + 2}" height="7" rx="2" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>',
        '</g>',
    ])


def pilgrim_staff():
    """Draw a wooden walking staff with a silver Seven-Lamps lantern head."""
    x, ty = STAFF_X, STAFF_TOP_Y
    return "\n".join([
        f'<line x1="{x}" y1="{ty}" x2="{x}" y2="{STAFF_BOT_Y}" stroke="{LEATHER_A}" stroke-width="{STAFF_W}" stroke-linecap="round"/>',
        f'<line x1="{x - 1.5}" y1="{ty + 6}" x2="{x - 1.5}" y2="{STAFF_BOT_Y - 4}" stroke="{LEATHER_AD}" stroke-width="{SW_THIN}"/>',
        f'<circle cx="{x}" cy="{ty - 18}" r="18" fill="{SILVER_HI}" opacity="0.45"/>',
        shape(poly([(x - 11, ty - 4), (x + 11, ty - 4), (x + 13, ty - 26), (x, ty - 38), (x - 13, ty - 26)]), SILVER, SW_MED),
        shape(poly([(x - 7, ty - 8), (x + 7, ty - 8), (x + 8, ty - 24), (x - 8, ty - 24)]), WHITE_A, SW_THIN),
        silver_emblem(x, ty - 16, EMBLEM_BOOK_R, WHITE_A),
        f'<rect x="{x - 6}" y="{ty - 4}" width="12" height="8" fill="{SILVER_D}" stroke="{INK}" stroke-width="{SW_HAIR}"/>',
    ])


def censer_chain(hip_x, belt_y, side=-1):
    """Draw a silver censer hanging on a chain from the hip."""
    cx, y0, y1 = (hip_x + 12) * side, belt_y + 12, belt_y + 62
    return "\n".join([
        f'<line x1="{(hip_x - 2) * side}" y1="{y0}" x2="{cx}" y2="{y1 - CENSER_R}" stroke="{SILVER_D}" stroke-width="{SW_MED}" stroke-dasharray="3 2"/>',
        f'<path d="M{cx},{y1 - CENSER_R - 8} q{-10 * side},-22 {4 * side},-38" stroke="{SMOKE_COL}" stroke-width="2.5" fill="none" opacity="0.75"/>',
        f'<circle cx="{cx}" cy="{y1}" r="{CENSER_R}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_MED}"/>',
        shape(poly([(cx - CENSER_R, y1 - 2), (cx + CENSER_R, y1 - 2), (cx, y1 - CENSER_R - 7)]), SILVER_HI, SW_THIN),
        f'<path d="M{cx - 6},{y1 + 3} h12 M{cx - 4},{y1 + 7} h8" stroke="{INK}" stroke-width="{SW_HAIR}"/>',
    ])


def prayer_book_chain(hip_x, belt_y, col=WINE_D, side=1):
    """Draw a prayer book hanging on a silver chain at the hip."""
    bx, by = (hip_x + 8) * side, belt_y + 38
    return "\n".join([
        f'<line x1="{(hip_x - 2) * side}" y1="{belt_y + 12}" x2="{bx}" y2="{by}" stroke="{SILVER_D}" stroke-width="{SW_MED}" stroke-dasharray="3 2"/>',
        f'<g transform="rotate({-8 * side} {bx + 6 * side} {by + 16})">',
        f'<rect x="{bx - BOOK_W / 2}" y="{by}" width="{BOOK_W}" height="{BOOK_H}" rx="2.5" fill="{col}" stroke="{INK}" stroke-width="{SW_MED}"/>',
        f'<rect x="{bx - BOOK_W / 2 + 3}" y="{by + 3}" width="{BOOK_W - 6}" height="{BOOK_H - 6}" fill="none" stroke="{SILVER}" stroke-width="{SW_HAIR}"/>',
        silver_emblem(bx, by + BOOK_H / 2, EMBLEM_BOOK_R, col),
        '</g>',
    ])


def lace_edge_path(x0, x1, y, bg_col, step=11):
    """Draw scalloped pierced lace edge between x0 and x1 at baseline y."""
    out = [f'<path d="M{x0},{y} L{x1},{y}" stroke="{LACE}" stroke-width="{SW_TRIM}"/>']
    x = x0 + step / 2
    while x < x1 - 2:
        out.append(f'<circle cx="{x:.1f}" cy="{y + 3:.1f}" r="{LACE_R}" fill="{LACE}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
        out.append(f'<circle cx="{x:.1f}" cy="{y + 3:.1f}" r="1.7" fill="{bg_col}"/>')
        x += step
    return "\n".join(out)


def woman_pilgrim(cx, cy, v=None):
    """Draw female Row A ('del Peregrino') healer figure."""
    v = dict(BASE_A, **(v or {}))
    cloth, cloth_d, back = v["cloth"], v["cloth_d"], v["back"]
    hem_y = HEM_SHORT_F if v["short"] else HEM_MID_F
    g = [f'<g transform="translate({cx},{cy})">']
    if v["cloak"]:
        g.append(shape(cr([(-68, 186), (68, 186), (96, 440), (104, 686), (0, 700), (-104, 686), (-96, 440)], t=0.25), DEEP_BLUE_D, SW_MAIN))
    g.append(shape(cr(sym([(12, 176), (58, 198), (54, 260), (42, 326), (54, 396), (34, 430), (0, 434)])), SKIN, SW_MED))
    g.append(shape(poly([(-48, SLIT_HIP_Y), (48, SLIT_HIP_Y), (50, hem_y + 4), (-50, hem_y + 4)]), cloth_d, SW_MED))
    g.append(female_base_body(LEATHER_A, LEATHER_AD, back=back))
    # Sleeves: detached long (bare shoulders) or rolled with forearm wraps
    for s in (1, -1):
        if v["rolled"]:
            g.append(shape(cr([(52 * s, 206), (72 * s, 208), (101 * s, 326), (80 * s, 330), (56 * s, 258)], t=0.25), cloth, SW_MAIN))
            g.append(shape(poly([(79 * s, 316), (101 * s, 312), (102 * s, 328), (80 * s, 332)]), WHITE_A, SW_THIN))
            g.append(shape(poly([(80 * s, 332), (101 * s, 328), (108 * s, 434), (90 * s, 436)]), WHITE_A, SW_THIN))
            for ky in (352, 376, 400, 420):
                dx = (ky - 332) * 0.08
                g.append(f'<path d="M{(81 + dx) * s:.1f},{ky} L{(100 + dx) * s:.1f},{ky - 5}" stroke="{WHITE_AD}" stroke-width="{SW_FOLD}"/>')
            g.append(f'<rect x="{92 * s - 3}" y="382" width="6" height="7" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
        else:
            sl = [(60 * s, 268), (82 * s, 264), (103 * s, 330), (109 * s, 434), (90 * s, 436), (81 * s, 335)]
            g.append(shape(cr(sl, t=0.25), cloth, SW_MAIN))
            g.append(shape(poly([(60 * s, 264), (82 * s, 260), (83 * s, 272), (61 * s, 276)]), SILVER, SW_HAIR))
            g.append(shape(poly([(90 * s, 424), (108 * s, 422), (109 * s, 434), (90 * s, 436)]), SILVER, SW_HAIR))
    # Tunic-dress with side slits to the hip and silver embroidered hem
    front_sk = [(-48, 360), (48, 360), (48, SLIT_HIP_Y), (34, hem_y), (-34, hem_y), (-48, SLIT_HIP_Y)]
    g.append(shape(poly(front_sk), cloth, SW_MAIN))
    g.append(f'<path d="M-48,{SLIT_HIP_Y} L-34,{hem_y} L34,{hem_y} L48,{SLIT_HIP_Y}" stroke="{SILVER}" stroke-width="{SW_TRIM}" fill="none"/>')
    for ex in range(-28, 29, 14):
        g.append(f'<polygon points="{ex},{hem_y - 10} {ex + 4},{hem_y - 5} {ex},{hem_y} {ex - 4},{hem_y - 5}" fill="{SILVER_HI}" stroke="{SILVER_D}" stroke-width="{SW_HAIR}"/>')
    g.append(shape(cr(sym([(15, 176), (52, 200), (50, 262), (42, 326), (50, 364)]), t=0.25), cloth, SW_MAIN))
    if not back:
        g.append(f'<path d="M-40,264 Q-20,286 -4,268 M40,264 Q20,286 4,268" stroke="{cloth_d}" stroke-width="{SW_FOLD}" fill="none"/>')
        g.append(stole_straight(hem_y + 34, STOLE_W_F, WHITE_A, 20, back=False))
        moz = [(-46, 178), (-16, 172), (16, 172), (46, 178), (62, 224), (36, 240), (0, 244), (-36, 240), (-62, 224)]
        g.append(shape(cr(moz, t=0.35), WHITE_A, SW_MAIN))
        g.append(f'<path d="M-58,220 Q0,244 58,220" stroke="{SILVER_D}" stroke-width="{SW_THIN}" fill="none"/>')
        g.append(shape(poly([(-15, 166), (15, 166), (17, 180), (-17, 180)]), WHITE_A, SW_MED))
        g.append(silver_buttons(0, 184, 236, step=17))
    else:
        diamond = f"M0,{DIAMOND_TOP_Y} L{DIAMOND_HW},{DIAMOND_MID_Y} L0,{DIAMOND_BOT_Y} L{-DIAMOND_HW},{DIAMOND_MID_Y} Z"
        g.append(shape(diamond, SKIN, SW_MED))
        g.append(f'<path d="{diamond}" fill="none" stroke="{SILVER}" stroke-width="{SW_TRIM}"/>')
        g.append(f'<line x1="0" y1="{DIAMOND_TOP_Y + 8}" x2="0" y2="{DIAMOND_BOT_Y - 8}" stroke="{SKIN_SHADE}" stroke-width="{SW_FOLD}"/>')
        moz_b = [(-44, 178), (44, 178), (60, 220), (32, 228), (0, 230), (-32, 228), (-60, 220)]
        g.append(shape(cr(moz_b, t=0.35), WHITE_A, SW_MAIN))
        g.append(f'<path d="M-56,216 Q0,232 56,216" stroke="{SILVER_D}" stroke-width="{SW_THIN}" fill="none"/>')
        g.append(stole_straight(hem_y + 34, STOLE_W_F, WHITE_A, 20, back=True))
    g.append(shape(poly([(-44, BELT_Y_F), (44, BELT_Y_F), (46, BELT_Y_F + BELT_H), (-46, BELT_Y_F + BELT_H)]), LEATHER_A, SW_MED))
    if not back:
        g.append(f'<rect x="-7" y="{BELT_Y_F - 1}" width="14" height="{BELT_H + 2}" fill="none" stroke="{SILVER}" stroke-width="{SW_TRIM}"/>')
    g.append(pouch_and_scroll(BELT_Y_F, 44, back=back))
    if v["cloak"]:
        for s in (1, -1):
            g.append(shape(cr([(22 * s, 178), (68 * s, 192), (96 * s, 440), (104 * s, 686), (68 * s, 686), (56 * s, 420), (42 * s, 250)], t=0.25), DEEP_BLUE, SW_MAIN))
        g.append(f'<circle cx="0" cy="182" r="{BROOCH_R}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_MED}"/>')
        g.append(f'<circle cx="0" cy="182" r="3" fill="{SILVER_HI}"/>')
    if v["staff"]:
        g.append(pilgrim_staff())
    if back:
        g.append(back_head_neatly())
    else:
        g.append(head("f", False))
        if v["hood"]:
            hood = [(-38, 176), (-50, 130), (-44, 62), (0, 34), (44, 62), (50, 130), (38, 176), (32, 118), (22, 72), (0, 58), (-22, 72), (-32, 118)]
            g.append(shape(cr(hood, t=0.3), WHITE_A, SW_MAIN))
            g.append(f'<path d="M-34,162 Q-40,100 0,58 Q40,100 34,162" fill="none" stroke="{SILVER}" stroke-width="{SW_TRIM}"/>')
    g.append("</g>")
    return "\n".join(g)


def man_pilgrim(cx, cy):
    """Draw male Row A ('del Peregrino') healer figure."""
    g = [f'<g transform="translate({cx},{cy})">']
    for s in (1, -1):
        g.append(shape(cr([(64 * s, 198), (94 * s, 296), (110 * s, 416), (84 * s, 420), (76 * s, 326), (62 * s, 258)], t=0.25), SKY, SW_MAIN))
        g.append(shape(poly([(84 * s, 404), (109 * s, 400), (111 * s, 416), (84 * s, 420)]), SILVER, SW_THIN))
        g.append(f'<ellipse cx="{102 * s}" cy="446" rx="{HAND_RX}" ry="{HAND_RY}" fill="{SKIN}" stroke="{INK}" stroke-width="{SW_MED}"/>')
    g.append(shape(poly([(56, 400), (46, 610), (10, 610), (2, 438), (-2, 438), (-10, 610), (-46, 610), (-56, 400)]), TROUSER_GREY, SW_MAIN))
    for s in (1, -1):
        g.append(f'<line x1="{27 * s}" y1="440" x2="{25 * s}" y2="594" stroke="{TROUSER_SHADE}" stroke-width="{SW_FOLD}"/>')
    g.append(knee_boots([(46, BOOT_KNEE_M), (48, 650), (34, 742), (48, 772), (6, 774), (8, 742), (10, 650), (10, BOOT_KNEE_M)], BOOT_KNEE_M, LEATHER_A, LEATHER_AD))
    g.append(shape(cr(sym([(18, 176), (72, 200), (64, 255), (58, 336), (62, 402), (70, HEM_TUN_M)]), t=0.25), SKY, SW_MAIN))
    g.append(shape(poly([(0, SLIT_HIP_Y), (26, HEM_TUN_M + 2), (-26, HEM_TUN_M + 2)]), TROUSER_GREY, SW_MED))
    for s in (1, -1):
        g.append(f'<path d="M0,{SLIT_HIP_Y} L{26 * s},{HEM_TUN_M} L{70 * s},{HEM_TUN_M}" stroke="{SILVER}" stroke-width="{SW_TRIM}" fill="none"/>')
        g.append(f'<path d="M{42 * s},432 Q{50 * s},520 {54 * s},{HEM_TUN_M - 16}" stroke="{SKY_D}" stroke-width="{SW_FOLD}" fill="none"/>')
    g.append(stole_straight(540, STOLE_W_M, WHITE_A, 22, back=False))
    moz_m = [(-54, 180), (-18, 172), (18, 172), (54, 180), (78, 228), (44, 246), (0, 250), (-44, 246), (-78, 228)]
    g.append(shape(cr(moz_m, t=0.35), WHITE_A, SW_MAIN))
    g.append(f'<path d="M-72,224 Q0,250 72,224" stroke="{SILVER_D}" stroke-width="{SW_THIN}" fill="none"/>')
    g.append(shape(poly([(-18, 164), (18, 164), (20, 180), (-20, 180)]), WHITE_A, SW_MED))
    g.append(silver_buttons(0, 184, 242, step=19))
    g.append(shape(poly([(-58, BELT_Y_M), (58, BELT_Y_M), (60, BELT_Y_M + BELT_H), (-60, BELT_Y_M + BELT_H)]), LEATHER_A, SW_MED))
    g.append(f'<rect x="-8" y="{BELT_Y_M - 2}" width="16" height="{BELT_H + 4}" fill="none" stroke="{SILVER}" stroke-width="{SW_TRIM}"/>')
    g.append(pouch_and_scroll(BELT_Y_M, 58, back=False))
    g.append(head("m", False))
    g.append("</g>")
    return "\n".join(g)


def woman_vigil(cx, cy, v=None):
    """Draw female Row B ('de la Vigilia') temple novice figure."""
    v = dict(BASE_B, **(v or {}))
    cloth, cloth_d, back = v["cloth"], v["cloth_d"], v["back"]
    hem_y = HEM_KNEE_F if v["knee"] else HEM_CASSOCK_F
    slit_y = SLIT_HIP_Y if v["side_open"] else SLIT_START_F
    g = [f'<g transform="translate({cx},{cy})">']
    if v["cape"]:
        g.append(shape(cr([(-58, 182), (58, 182), (82, 342), (0, 354), (-82, 342)], t=0.3), WINE_D, SW_MAIN))
    g.append(female_base_body(BOOT_VIGIL, BOOT_VIGIL_D, back=back))
    for s in (1, -1):
        sl = [(54 * s, 200), (74 * s, 208), (106 * s, 434), (88 * s, 436), (62 * s, 260)]
        g.append(shape(cr(sl, t=0.25), cloth, SW_MAIN))
        g.append(shape(poly([(88 * s, 422), (105 * s, 420), (106 * s, 434), (88 * s, 436)]), SILVER, SW_HAIR))
    cass = sym([(16, 174), (54, 198), (52, 262), (42, 326), (56, 396), (64, hem_y)])
    g.append(shape(cr(cass, t=0.25), cloth, SW_MAIN))
    g.append(shape(poly([(-16, COLLAR_TOP_Y), (16, COLLAR_TOP_Y), (18, COLLAR_BOT_Y), (-18, COLLAR_BOT_Y)]), cloth, SW_MED))
    g.append(f'<line x1="-16" y1="{COLLAR_TOP_Y + 2}" x2="16" y2="{COLLAR_TOP_Y + 2}" stroke="{SILVER}" stroke-width="{SW_FOLD}"/>')
    if back:
        g.append(f'<line x1="0" y1="{SURP_Y_F}" x2="0" y2="{hem_y - 4}" stroke="{cloth_d}" stroke-width="{SW_MED}"/>')
        for sx in (-28, 28):
            g.append(f'<path d="M{sx},382 Q{sx * 1.15},470 {sx * 1.25},{hem_y - 8}" stroke="{cloth_d}" stroke-width="{SW_FOLD}" fill="none"/>')
    elif v["side_open"]:
        g.append(shape(poly([(14, slit_y), (58, slit_y), (66, hem_y + 2), (12, hem_y + 2)]), SKIN, SW_MED))
        g.append(f'<path d="M14,{slit_y} L12,{hem_y}" stroke="{SILVER}" stroke-width="{SW_MED}"/>')
        g.append(silver_buttons(0, 266, 322, step=18))
        g.append(silver_buttons(10, 386, hem_y - 14, step=22))
    else:
        g.append(shape(poly([(0, slit_y), (26, hem_y + 2), (-26, hem_y + 2)]), SKIN, SW_MED))
        g.append(f'<path d="M-26,{hem_y} L0,{slit_y} L26,{hem_y}" stroke="{SILVER}" stroke-width="{SW_MED}" fill="none"/>')
        g.append(silver_buttons(0, 260, slit_y - 10, step=20))
    if not back:
        open_bot = 266 if v["side_open"] else 250
        g.append(shape(poly([(-9, 180), (9, 180), (0, open_bot)]), SKIN, SW_THIN))
        g.append(f'<path d="M-9,180 L0,{open_bot} L9,180" stroke="{SILVER}" stroke-width="{SW_FOLD}" fill="none"/>')
        g.append(f'<path d="M-4,226 Q-7,236 -2,244 M4,226 Q7,236 2,244" stroke="{SKIN_SHADE}" stroke-width="{SW_THIN}" fill="none"/>')
        g.append(silver_buttons(0, 168, 174, step=20, r=2.8))
    if v["surplice_sleeves"] == "wide":
        for s in (1, -1):
            g.append(shape(cr([(52 * s, 198), (82 * s, 272), (104 * s, 386), (62 * s, 402), (50 * s, 312)], t=0.25), WHITE_B, SW_MAIN))
            g.append(lace_edge_path(min(62 * s, 104 * s), max(62 * s, 104 * s), 392, cloth))
    surp = [(-48, 188), (48, 188), (58, 290), (62, SURP_Y_F), (-62, SURP_Y_F), (-58, 290)] if back else [
        (-48, 192), (-14, 178), (0, 286), (14, 178), (48, 192), (56, 290), (62, SURP_Y_F), (-62, SURP_Y_F), (-56, 290)]
    g.append(shape(poly(surp), WHITE_B, SW_MAIN))
    g.append(lace_edge_path(-60, 60, SURP_Y_F, cloth))
    if not back:
        g.append(f'<path d="M-14,178 L0,286 L14,178" stroke="{LACE}" stroke-width="{SW_TRIM}" fill="none"/>')
    if v["surplice_sleeves"] == "none":
        for s in (1, -1):
            g.append(f'<path d="M{48 * s},192 Q{58 * s},240 {52 * s},284" stroke="{LACE}" stroke-width="{SW_TRIM}" fill="none"/>')
    g.append(stole_crossed(516, STOLE_W_F, WHITE_B, waist_y=326, back=back))
    g.append(censer_chain(50, 326, side=1 if back else -1))
    if v["book"]:
        g.append(prayer_book_chain(50, 326, WINE_D, side=-1 if back else 1))
    if v["cape"]:
        for s in (1, -1):
            g.append(shape(cr([(18 * s, 176), (58 * s, 186), (82 * s, 342), (48 * s, 348), (32 * s, 240)], t=0.3), WINE_D, SW_MAIN))
        g.append(f'<path d="M-18,184 Q0,194 18,184" stroke="{SILVER}" stroke-width="{SW_MED}" fill="none"/>')
        for s in (1, -1):
            g.append(f'<circle cx="{18 * s}" cy="184" r="{CLASP_R}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    g.append(back_head_neatly() if back else head("f", False))
    g.append("</g>")
    return "\n".join(g)


def man_vigil(cx, cy):
    """Draw male Row B ('de la Vigilia') temple novice with floor cassock and biretta."""
    g = [f'<g transform="translate({cx},{cy})">']
    for s in (1, -1):
        g.append(shape(cr([(64 * s, 198), (94 * s, 296), (110 * s, 424), (84 * s, 428), (76 * s, 326), (62 * s, 258)], t=0.25), WINE, SW_MAIN))
        g.append(shape(poly([(86 * s, 414), (109 * s, 410), (110 * s, 426), (86 * s, 428)]), SILVER, SW_HAIR))
        g.append(f'<ellipse cx="{102 * s}" cy="448" rx="{HAND_RX}" ry="{HAND_RY}" fill="{SKIN}" stroke="{INK}" stroke-width="{SW_MED}"/>')
        g.append(shape(poly([(40 * s, 728), (48 * s, 772), (6 * s, 774), (10 * s, 728)]), BOOT_VIGIL, SW_MAIN))
    cass_m = sym([(18, 174), (72, 200), (64, 258), (58, 336), (66, 440), (76, 600), (80, HEM_CASSOCK_M)])
    g.append(shape(cr(cass_m, t=0.25), WINE, SW_MAIN))
    g.append(shape(poly([(-20, COLLAR_TOP_Y - 2), (20, COLLAR_TOP_Y - 2), (22, COLLAR_BOT_Y), (-22, COLLAR_BOT_Y)]), WINE, SW_MED))
    g.append(f'<line x1="-20" y1="{COLLAR_TOP_Y}" x2="20" y2="{COLLAR_TOP_Y}" stroke="{SILVER}" stroke-width="{SW_FOLD}"/>')
    g.append(f'<line x1="0" y1="378" x2="0" y2="{HEM_CASSOCK_M - 6}" stroke="{WINE_D}" stroke-width="{SW_THIN}"/>')
    g.append(silver_buttons(0, 184, 256, step=22))
    g.append(silver_buttons(0, 388, HEM_CASSOCK_M - 12, step=26))
    for fx in (-42, 42):
        g.append(f'<path d="M{fx},420 Q{fx * 1.18},570 {fx * 1.32},{HEM_CASSOCK_M - 16}" stroke="{WINE_D}" stroke-width="{SW_FOLD}" fill="none"/>')
    for s in (1, -1):
        g.append(shape(cr([(66 * s, 200), (96 * s, 280), (114 * s, 396), (72 * s, 408), (60 * s, 312)], t=0.25), WHITE_B, SW_MAIN))
        g.append(lace_edge_path(min(72 * s, 114 * s), max(72 * s, 114 * s), 400, WINE))
    surp_m = [(-60, 194), (-18, 178), (0, 276), (18, 178), (60, 194), (66, 290), (70, SURP_Y_M), (-70, SURP_Y_M), (-66, 290)]
    g.append(shape(poly(surp_m), WHITE_B, SW_MAIN))
    g.append(lace_edge_path(-68, 68, SURP_Y_M, WINE))
    g.append(f'<path d="M-18,178 L0,276 L18,178" stroke="{LACE}" stroke-width="{SW_TRIM}" fill="none"/>')
    g.append(stole_crossed(556, STOLE_W_M, WHITE_B, waist_y=336, back=False))
    g.append(censer_chain(62, 336, side=-1))
    g.append(head("m", False))
    g.append(shape(poly([(-42, 52), (42, 52), (37, 84), (-37, 84)]), WINE, SW_MAIN))
    g.append(shape(poly([(-42, 52), (-8, 42), (38, 46), (42, 52)]), WINE_D, SW_MED))
    g.append(f'<path d="M-12,52 L-10,82 M14,52 L12,82" stroke="{WINE_D}" stroke-width="{SW_MED}"/>')
    g.append(f'<circle cx="0" cy="40" r="{POM_R}" fill="{SILVER}" stroke="{INK}" stroke-width="{SW_HAIR}"/>')
    g.append("</g>")
    return "\n".join(g)


FIGS = [
    ("pilgrim_f", "Sanadora · base", {},
     ["Túnica azul cielo con aberturas a la cadera,", "muceta blanca abotonada, estola y mangas sueltas"]),
    ("pilgrim_f", "La misma, de espalda", {"back": True},
     ["Muceta redonda, rombo abierto en la espalda", "y estola blanca cayendo tras la nuca"]),
    ("pilgrim_f", "Otra semilla", dict(cloth=DEEP_BLUE, cloth_d=DEEP_BLUE_D, short=True, hood=True, rolled=True),
     ["Azul profundo, vestido más corto, muceta con", "capucha alzada y mangas arremangadas con vendas"]),
    ("pilgrim_f", "Otra semilla", dict(cloak=True, staff=True),
     ["Capa larga de viaje abierta sobre la base", "y bastón de peregrino con farol de plata"]),
    ("pilgrim_m", "Sanador · base", {},
     ["Túnica azul cielo abierta sobre pantalón gris", "civil, muceta, estola, cinto y botas de viaje"]),
    ("vigil_f", "Sanadora · base", {},
     ["Sotana vino entallada con botones abiertos", "en escote y muslo, sobrepelliz calada y estola"]),
    ("vigil_f", "La misma, de espalda", {"back": True},
     ["Espalda de la sobrepelliz con borde calado,", "línea de la sotana vino, estola e incensario"]),
    ("vigil_f", "Otra semilla", dict(cloth=TEAL, cloth_d=TEAL_D, surplice_sleeves="none", side_open=True),
     ["Sotana verde azulado abierta hasta la cadera", "en un costado y sobrepelliz sin mangas"]),
    ("vigil_f", "Otra semilla", dict(knee=True, cape=True, book=True),
     ["Sotana a la rodilla, manteo corto sobre", "la sobrepelliz y devocionario en cadena de plata"]),
    ("vigil_m", "Sanador · base", {},
     ["Sotana vino abotonada hasta el suelo, sobrepelliz", "calada, estola cruzada, incensario y bonete"]),
]


def build(out_svg):
    """Build the SVG sketch sheet comparing both Uncommon healer approaches."""
    s = [
        f'<svg xmlns="http://www.w3.org/2000/svg" width="{CANVAS_W}" height="{CANVAS_H}" '
        f'viewBox="0 0 {CANVAS_W} {CANVAS_H}" font-family="Segoe UI, Arial">',
        f'<rect width="{CANVAS_W}" height="{CANVAS_H}" fill="{BG}"/>',
        f'<text x="{TITLE_X}" y="{TITLE_Y}" font-size="{FS_TITLE}" font-weight="700" fill="{TEXT_MAIN}">'
        'Boceto · Sanador Poco común: dos enfoques</text>',
        f'<text x="{TITLE_X}" y="{SUB_Y}" font-size="{FS_SUB}" fill="{TEXT_MUTED}">'
        'A «del Peregrino» y B «de la Vigilia». Plata como metal del rango; el Común sin metal noble, '
        'el Raro con oro. Sin ropa civil.</text>',
        f'<rect x="{DIVIDER_X}" y="{DIV_A_Y}" width="{DIVIDER_W}" height="2" fill="{PANEL_BORDER}"/>',
        f'<text x="{TITLE_X}" y="{ROW_A_LBL_Y}" font-size="{FS_ROW}" font-weight="700" fill="{DEEP_BLUE}">'
        'Fila A · «del Peregrino» (sanador de camino)</text>',
        f'<rect x="{DIVIDER_X}" y="{DIV_B_Y}" width="{DIVIDER_W}" height="2" fill="{PANEL_BORDER}"/>',
        f'<text x="{TITLE_X}" y="{ROW_B_LBL_Y}" font-size="{FS_ROW}" font-weight="700" fill="{WINE}">'
        'Fila B · «de la Vigilia» (novicio del templo)</text>',
    ]
    for k, (kind, title, opts, lines) in enumerate(FIGS):
        row, col = divmod(k, 5)
        cx, top = COL_X0 + col * COL_STEP, ROW_Y0 + row * ROW_STEP
        s.append(f'<text x="{cx}" y="{top + TITLE_DY}" font-size="{FS_FIG}" font-weight="700" text-anchor="middle" fill="{TEXT_MAIN}">{title}</text>')
        if kind == "pilgrim_f":
            s.append(woman_pilgrim(cx, top + FIG_DY, opts))
        elif kind == "pilgrim_m":
            s.append(man_pilgrim(cx, top + FIG_DY))
        elif kind == "vigil_f":
            s.append(woman_vigil(cx, top + FIG_DY, opts))
        else:
            s.append(man_vigil(cx, top + FIG_DY))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top + CAP_DY + j * CAP_LINE}" font-size="{FS_CAP}" text-anchor="middle" fill="{TEXT_MAIN}">{t}</text>')
    s.append(f'<rect x="{FOOTER_X}" y="{FOOTER_Y}" width="{FOOTER_W}" height="{FOOTER_H}" rx="{FOOTER_RX}" fill="{PANEL_BG}" stroke="{PANEL_BORDER}"/>')
    s.append(silver_emblem(FOOTER_EMBLEM_X, FOOTER_EMBLEM_Y, FOOTER_EMBLEM_R, WHITE_A))
    s.append(
        f'<text x="{FOOTER_TEXT_X}" y="{FOOTER_EMBLEM_Y + 6}" font-size="{FS_FOOT}" font-weight="600" fill="{TEXT_MAIN}">'
        'Común: lino sin metal · Poco común: plata · Raro (Custodia): blanco y oro</text>'
    )
    s.append('</svg>')
    with open(out_svg, "w", encoding="utf-8") as fh:
        fh.write("\n".join(s))
    return CANVAS_W, CANVAS_H


if __name__ == "__main__":
    d = sys.argv[1]
    svg = os.path.abspath(os.path.join(d, "sanador_poco_comun_ab.svg"))
    render(svg, *build(svg), svg.replace(".svg", ".png"))
