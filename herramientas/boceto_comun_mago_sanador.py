# Sketch sheet: Common mage and healer robes, female and male (SVG -> PNG via Edge headless).
import math, sys, subprocess, os

def cr(pts, closed=True, t=0.5):
    """Catmull-Rom through pts -> SVG path d."""
    n = len(pts)
    P = pts if closed else [pts[0]] + pts + [pts[-1]]
    d = f"M{pts[0][0]:.1f},{pts[0][1]:.1f}"
    rng = range(n) if closed else range(1, len(P) - 2)
    for i in rng:
        if closed:
            p0, p1, p2, p3 = P[(i-1) % n], P[i], P[(i+1) % n], P[(i+2) % n]
        else:
            p0, p1, p2, p3 = P[i-1], P[i], P[i+1], P[i+2]
        c1 = (p1[0] + (p2[0]-p0[0])*t/3, p1[1] + (p2[1]-p0[1])*t/3)
        c2 = (p2[0] - (p3[0]-p1[0])*t/3, p2[1] - (p3[1]-p1[1])*t/3)
        d += f" C{c1[0]:.1f},{c1[1]:.1f} {c2[0]:.1f},{c2[1]:.1f} {p2[0]:.1f},{p2[1]:.1f}"
    return d + (" Z" if closed else "")

def sym(half):
    """Right-half points top->bottom; returns closed symmetric outline."""
    return half + [(-x, y) for x, y in reversed(half)]

def poly(pts):
    return "M" + " L".join(f"{x:.1f},{y:.1f}" for x, y in pts) + " Z"

def mirror(pts):
    return [(-x, y) for x, y in pts]

INK = "#2a2420"
def shape(d, fill, sw=2, stroke=INK, extra=""):
    return f'<path d="{d}" fill="{fill}" stroke="{stroke}" stroke-width="{sw}" stroke-linejoin="round" {extra}/>'

SKIN = "#f4dccb"; HAIR_F = "#8a5a35"; HAIR_M = "#5b4030"
LEATHER = "#6e4a2c"; LEATHER_D = "#4d321d"; BRASS = "#b8924a"; IRON = "#7d8088"

def num(x, y, k):
    return (f'<circle cx="{x}" cy="{y}" r="11" fill="#fff" stroke="#c23b2a" stroke-width="2"/>'
            f'<text x="{x}" y="{y+4.5}" font-size="13" font-weight="700" text-anchor="middle" fill="#c23b2a">{k}</text>')

def emblem(x, y, r, col="#c9a24a", bg="#f7f1e1"):
    """Temple of the Seven Lamps: seven small flames round a central flame, in a ring."""
    s = f'<circle cx="{x}" cy="{y}" r="{r}" fill="{bg}" stroke="{col}" stroke-width="{max(1.2, r/8):.1f}"/>'
    def flame(fx, fy, h, ang=0):
        w = h*0.42
        d = (f"M{fx},{fy - h*0.6} C{fx + w},{fy - h*0.1} {fx + w*0.8},{fy + h*0.4} {fx},{fy + h*0.4} "
             f"C{fx - w*0.8},{fy + h*0.4} {fx - w},{fy - h*0.1} {fx},{fy - h*0.6} Z")
        return f'<path d="{d}" fill="{col}" transform="rotate({ang} {fx} {fy})"/>'
    s += flame(x, y, r*0.75)
    for i in range(7):
        a = -math.pi/2 + i*2*math.pi/7
        fx, fy = x + math.cos(a)*r*0.68, y + math.sin(a)*r*0.68
        s += flame(fx, fy, r*0.28, math.degrees(a) + 90)
    return s

def leaf(x, y, s, ang, col="#6f8f5a"):
    d = f"M{x},{y} C{x+s*0.5},{y-s*0.35} {x+s*0.9},{y-s*0.2} {x+s},{y} C{x+s*0.9},{y+s*0.2} {x+s*0.5},{y+s*0.35} {x},{y} Z"
    return f'<path d="{d}" fill="{col}" stroke="{INK}" stroke-width="0.8" transform="rotate({ang} {x} {y})"/>'

def sprig(x, y, s, flip=1, col="#6f8f5a"):
    out = f'<path d="M{x},{y} q{8*flip},{-s*0.5} {2*flip},{-s}" fill="none" stroke="{col}" stroke-width="1.5"/>'
    for k in range(3):
        yy = y - s*0.25 - k*s*0.25
        out += leaf(x + 3*flip, yy, s*0.38, -30 if flip > 0 else 210, col)
        out += leaf(x + 1*flip, yy - 4, s*0.34, 200 if flip > 0 else -20, col)
    return out

def head(sex, healer):
    hair = HAIR_F if sex == "f" else HAIR_M
    s = shape(poly([(-11, 150), (11, 150), (12, 192), (-12, 192)]), SKIN, 1.5)
    if sex == "f":
        back = cr([(-44, 110), (-40, 70), (0, 52), (40, 70), (44, 110), (46, 168), (30, 172), (-30, 172), (-46, 168)])
        s += shape(back, hair, 1.5)
    s += shape(cr([(0, 78), (33, 95), (34, 135), (20, 160), (0, 168), (-20, 160), (-34, 135), (-33, 95)]), SKIN, 1.5)
    # eyes
    for ex in (-14, 14):
        s += f'<ellipse cx="{ex}" cy="{126}" rx="6" ry="7.5" fill="#5a3a2a"/><ellipse cx="{ex+1.5}" cy="{123}" rx="2" ry="2.4" fill="#fff"/>'
    s += f'<path d="M-4,150 q4,3 8,0" stroke="{INK}" stroke-width="1.3" fill="none"/>'
    if sex == "f":
        s += shape(cr([(-38, 120), (-36, 80), (0, 62), (36, 80), (38, 120), (26, 100), (14, 108), (2, 98), (-12, 108), (-24, 100)]), hair, 1.5)
    else:
        s += shape(cr([(-37, 118), (-38, 80), (-14, 60), (16, 60), (38, 80), (37, 118), (28, 98), (18, 104), (8, 94), (-6, 104), (-18, 96), (-28, 104)]), hair, 1.5)
    if healer:
        # linen circlet with a small lamp charm
        s += f'<path d="M-36,96 Q0,80 36,96" stroke="#efe6cf" stroke-width="5" fill="none"/><path d="M-36,96 Q0,80 36,96" stroke="{INK}" stroke-width="0.8" fill="none"/>'
        s += emblem(0, 86, 7, "#b8924a", "#efe6cf")
    return s

BASE = dict(hem="long", neck="collar", sleeves="bell", capelet=True, belt="leather", book=True)

def figure(sex, kind, cx, cy, pal, v=None):
    v = dict(BASE, **(v or {}))
    healer = kind == "sanador"
    f = sex == "f"
    g = [f'<g transform="translate({cx},{cy})">']
    W = 1.0 if f else 1.18
    # hood fallen, behind the shoulders
    if v["capelet"]:
        g.append(shape(cr([(-50*W, 205), (-40*W, 178), (0, 186), (40*W, 178), (50*W, 205), (0, 222)]), pal["cape_d"], 1.5))
    def legs_and_boots():
        if f:
            legR = [(54, 400), (52, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 420)]
            for L in (legR, mirror(legR)):
                g.append(shape(poly(L), SKIN, 1.5))
            bootR = [(39, 595), (43, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (9, 595)]
        else:
            bootR = [(46, 600), (48, 650), (34, 742), (48, 772), (6, 774), (8, 742), (10, 650), (10, 600)]
            trouser = poly([(54, 420), (46, 610), (10, 610), (2, 430), (-2, 430), (-10, 610), (-46, 610), (-54, 420)])
            g.append(shape(trouser, "#6b6f78", 1.5))
        for L in (bootR, mirror(bootR)):
            g.append(shape(poly(L), LEATHER, 1.8))
            top = L[0][1]
            cuff = [(L[0][0]+3*(1 if L[0][0] > 0 else -1), top - 6), (L[-1][0]-2*(1 if L[0][0] > 0 else -1), top - 6), (L[-1][0], top + 12), (L[0][0], top + 12)]
            g.append(shape(poly(cuff), "#8a6440", 1.5))
            # buckle strap
            yb = top + 70
            g.append(f'<rect x="{min(L[0][0], L[-1][0])-2}" y="{yb}" width="{abs(L[0][0]-L[-1][0])+4}" height="7" fill="{LEATHER_D}" stroke="{INK}" stroke-width="1"/>')
            bx = (L[0][0] + L[-1][0]) / 2
            g.append(f'<rect x="{bx-4}" y="{yb-1}" width="8" height="9" fill="none" stroke="{BRASS}" stroke-width="2"/>')
    if f:
        g.append(shape(cr(sym([(12, 176), (58, 198), (56, 260), (40, 300), (0, 300)])), SKIN, 1.5))
        armR = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
        for L in (armR, mirror(armR)):
            g.append(shape(cr(L), SKIN, 1.5))
    early_legs = not f or v["hem"] == "mini"
    if early_legs:
        legs_and_boots()
    # sleeves (behind the body for the back half, simple: draw before tunic)
    if f:
        slR = [(58, 198), (92, 300), (122, 418), (140, 442), (78, 432), (70, 330), (54, 250)]
        if v["sleeves"] == "detached":
            slR = [(80, 262), (100, 320), (122, 418), (140, 442), (78, 432), (76, 340), (66, 272)]
        handR = (100, 452)
    else:
        slR = [(72, 200), (96, 300), (112, 410), (126, 428), (84, 428), (78, 330), (64, 255)]
        handR = (104, 442)
    for side in (1, -1):
        hx, hy = handR[0]*side, handR[1]
        g.append(shape(poly([(hx-10*side, hy-40), (hx+6*side, hy-40), (hx+8*side, hy), (hx-8*side, hy)]), SKIN, 1.2))
        g.append(f'<ellipse cx="{hx}" cy="{hy+8}" rx="11" ry="15" fill="{SKIN}" stroke="{INK}" stroke-width="1.5"/>')
    for side in (1, -1) if v["sleeves"] != "none" else ():
        pts = [(x*side, y) for x, y in slR]
        g.append(shape(cr(pts), pal["robe"], 2))
        # turned-back cuff
        c = slR
        cuff = [(c[3][0]*side, c[3][1]), (c[4][0]*side, c[4][1]), (c[4][0]*side + 2*side, c[4][1]-16), (c[3][0]*side - 6*side, c[3][1]-18)]
        g.append(shape(poly(cuff), pal["trim"], 1.5))
        # fold lines
        g.append(f'<path d="M{(c[0][0]+8)*side},{c[0][1]+30} Q{(c[1][0]+6)*side},{c[1][1]+40} {(c[3][0]-20)*side},{c[3][1]-24}" stroke="{pal["robe_d"]}" stroke-width="2" fill="none"/>')
        if v["sleeves"] == "detached":
            g.append(shape(cr([(c[0][0]*side, c[0][1]-4), (c[6][0]*side, c[6][1]-4), (c[6][0]*side, c[6][1]+8), (c[0][0]*side, c[0][1]+8)], t=0.2), pal["trim"], 1.2))
    if v["sleeves"] == "none":
        for side in (1, -1):
            g.append(shape(poly([(84*side, 380), (104*side, 376), (108*side, 432), (90*side, 436)]), LEATHER, 1.5))
            g.append(f'<path d="M{86*side},400 L{106*side},397 M{88*side},418 L{107*side},415" stroke="{BRASS}" stroke-width="2"/>')
    # tunic body
    if f:
        top = [(14, 176), (58, 198)] if v["neck"] != "off" else [(10, 232), (56, 224)]
        if v["sleeves"] == "none" and v["neck"] != "off":
            top = [(14, 176), (40, 196), (46, 214)]
        mid = [(54, 248), (56, 282), (41, 326)]
        if v["hem"] == "mini":
            back = top + mid + [(58, 400), (64, 462), (66, 484)]
            g.append(shape(cr(sym(back)), pal["robe"], 2))
            g.append(shape(poly([(-66, 470), (66, 470), (66, 484), (-66, 484)]), pal["trim"], 1.2))
            g.append(f'<path d="M30,330 L36,470 M-30,330 L-36,470" stroke="{pal["robe_d"]}" stroke-width="2"/>')
        else:
            g.append(shape(cr(sym(top + mid + [(58, 400), (66, 470), (76, 560), (80, 652)])), pal["robe_d"], 2))
            legs_and_boots()
            for side in (1, -1):
                sp = [(56*side, 420), (66*side, 470), (76*side, 560), (80*side, 652), (60*side, 655), (58*side, 520)]
                g.append(shape(cr(sp), pal["robe"], 1.8))
                g.append(shape(poly([(80*side, 640), (60*side, 643), (60*side, 655), (80*side, 652)]), pal["trim"], 1.2))
            if v["hem"] == "short_front":
                front = top + mid + [(46, 380), (38, 440), (20, 476), (0, 486)]
                g.append(shape(cr(front + [(-x, y) for x, y in reversed(front[:-1])]), pal["robe"], 2))
                g.append(f'<path d="M46,380 Q42,440 20,476 Q0,490 -20,476 Q-42,440 -46,380" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
            else:
                front = top + mid + [(46, 380), (24, 440), (36, 530), (52, 648)]
                g.append(shape(cr(sym(front)), pal["robe"], 2))
                for side in (1, -1):
                    g.append(f'<path d="M{46*side},380 Q{20*side},440 {36*side},530 T{52*side},648" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
                g.append(shape(poly([(-52, 634), (52, 634), (52, 650), (-52, 650)]), pal["trim"], 1.2))
        g.append(f'<path d="M-44,262 Q-24,292 -4,270 M44,262 Q24,292 4,270" stroke="{pal["robe_d"]}" stroke-width="2" fill="none"/>')
        if v["neck"] == "collar":
            g.append(f'<path d="M-14,176 Q0,192 14,176" stroke="{pal["trim"]}" stroke-width="4" fill="none"/>')
        elif v["neck"] == "off":
            g.append(f'<path d="{cr([(-56, 224), (-30, 236), (0, 246), (30, 236), (56, 224)], closed=False)}" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
            g.append(f'<path d="M-6,246 Q-20,262 -36,252 M6,246 Q20,262 36,252" stroke="#c9a89a" stroke-width="1.5" fill="none"/>')
        elif v["neck"] == "keyhole":
            g.append(shape("M0,236 C14,252 14,280 0,292 C-14,280 -14,252 0,236 Z", SKIN, 2))
            g.append(f'<path d="M0,236 C14,252 14,280 0,292 C-14,280 -14,252 0,236 Z" fill="none" stroke="{pal["trim"]}" stroke-width="3"/>')
            g.append(f'<path d="M-14,176 Q0,192 14,176" stroke="{pal["trim"]}" stroke-width="4" fill="none"/>')
        elif v["neck"] == "v":
            g.append(shape("M-16,177 L16,177 L0,288 Z", SKIN, 1.5))
            g.append(f'<path d="M-16,177 L0,288 L16,177" stroke="{pal["trim"]}" stroke-width="4" fill="none"/>')
            g.append(f'<path d="M-4,262 Q-8,276 -2,286 M4,262 Q8,276 2,286" stroke="#c9a89a" stroke-width="1.3" fill="none"/>')
        waist_y, waist_w, hip_w = 326, 42, 58
    else:
        bodyR = [(16, 176), (72, 200), (64, 255), (63, 300), (55, 332), (60, 400), (66, 560), (70, 680)]
        g.append(shape(cr(sym(bodyR)), pal["robe"], 2))
        # front opening from waist down showing the civil trousers
        g.append(shape(poly([(0, 420), (24, 680), (-24, 680)]), "#6b6f78", 1.5))
        g.append(f'<path d="M0,420 L24,680 M0,420 L-24,680" stroke="{pal["trim"]}" stroke-width="5" fill="none"/>')
        g.append(f'<path d="M-70,664 L-24,664 M24,664 L70,664" stroke="{pal["trim"]}" stroke-width="10"/>')
        g.append(f'<path d="M-16,176 L0,196 L16,176" stroke="{pal["trim"]}" stroke-width="4" fill="none"/>')
        for xx in (-40, 40):
            g.append(f'<path d="M{xx},440 Q{xx*1.15},560 {xx*1.3},660" stroke="{pal["robe_d"]}" stroke-width="2" fill="none"/>')
        waist_y, waist_w, hip_w = 336, 56, 60
    # healer: front tabard (male) / stole (both)
    if healer and not f:
        tab = [(30, 250), (34, 330), (40, 420), (44, 600), (0, 620), (-44, 600), (-40, 420), (-34, 330), (-30, 250)]
        g.append(shape(poly(tab), pal["accent"], 2))
        g.append(f'<path d="M-44,590 L44,590" stroke="{pal["trim"]}" stroke-width="4"/>')
        g.append(emblem(0, 470, 26, "#b8924a", pal["trim"]))
        g.append(sprig(-30, 585, 34, 1) + sprig(30, 585, 34, -1))
    # capelet with points
    cw = 1.0 if f else 1.2
    if not v["capelet"]:
        capR = None
    else:
        capR = [(16, 170), (60*cw, 194), (80*cw, 236), (68*cw, 262), (54*cw, 244), (38*cw, 272), (22*cw, 252), (0, 268)]
    if capR:
        g.append(shape(cr(sym(capR), t=0.35), pal["cape"], 2))
        g.append(f'<path d="{cr([(x, y+4) for x, y in sym(capR)][2:-2], closed=False)}" stroke="{pal["trim"]}" stroke-width="2.5" fill="none" stroke-dasharray="6 4"/>')
    # stole for healers (over the capelet)
    if healer:
        for side in (1, -1):
            x0 = 16*side
            st = [(x0, 176), (x0 + 12*side, 180), (x0 + 16*side, 560 if f else 520), (x0 - 2*side, 560 if f else 520)]
            g.append(shape(poly(st), pal["stole"], 1.6))
            yb = (560 if f else 520)
            g.append(emblem(x0 + 7*side, yb - 24, 12, "#b8924a", "#f8f4ea"))
            for k in range(5):
                g.append(f'<line x1="{x0 - 1*side + k*4*side}" y1="{yb}" x2="{x0 - 1*side + k*4*side}" y2="{yb + 12}" stroke="{pal["stole"]}" stroke-width="2"/>')
    # brass clasp
    if capR:
        g.append(f'<circle cx="0" cy="186" r="7" fill="{BRASS}" stroke="{INK}" stroke-width="1.5"/>')
    # crystal (mage) pendant
    if not healer:
        g.append(f'<path d="M-12,180 L0,236 L12,180" stroke="{LEATHER_D}" stroke-width="1.3" fill="none"/>')
        g.append(shape(poly([(0, 230), (6, 238), (4, 256), (0, 262), (-4, 256), (-6, 238)]), "#9fd3e6", 1.2))
    # belt
    by = waist_y
    if healer:
        g.append(shape(poly([(-waist_w-2, by-14), (waist_w+2, by-14), (waist_w+4, by+6), (-waist_w-4, by+6)]), pal["accent"], 1.5))
    if v["belt"] == "corset":
        g.append(shape(poly([(-46, by-40), (46, by-40), (42, by+16), (-42, by+16)]), LEATHER, 1.8))
        g.append(f'<path d="M-6,{by-36} L6,{by-26} M6,{by-36} L-6,{by-26} M-6,{by-22} L6,{by-12} M6,{by-22} L-6,{by-12} M-6,{by-8} L6,{by+2} M6,{by-8} L-6,{by+2}" stroke="#e8dcc0" stroke-width="2"/>')
        g.append(f'<path d="M-6,{by+4} q-4,18 -10,30 M6,{by+4} q4,18 8,28" stroke="#e8dcc0" stroke-width="2" fill="none"/>')
    elif v["belt"] == "sash":
        g.append(shape(poly([(-waist_w-3, by-4), (waist_w+3, by-4), (waist_w+5, by+16), (-waist_w-5, by+16)]), pal.get("sash", "#8a3b3b"), 1.8))
        g.append(shape(cr([(waist_w-8, by+6), (waist_w+4, by+10), (waist_w+10, by+70), (waist_w-4, by+74)], t=0.2), pal.get("sash", "#8a3b3b"), 1.5))
    else:
        g.append(shape(poly([(-waist_w-3, by), (waist_w+3, by), (waist_w+5, by+16), (-waist_w-5, by+16)]), LEATHER, 1.8))
        g.append(f'<rect x="-9" y="{by-2}" width="18" height="20" fill="none" stroke="{BRASS}" stroke-width="3"/>')
    if not healer and v["belt"] == "leather":
        # rope cord with tassel
        g.append(f'<path d="M-6,{by+16} Q-10,{by+50} -16,{by+80}" stroke="#d8c79c" stroke-width="3" fill="none"/>')
        g.append(shape(poly([(-16, by+78), (-10, by+96), (-22, by+96)]), "#d8c79c", 1))
    # hangings
    hx = waist_w + 8
    if not healer:
        # book strapped to the right hip
        if v["book"]: g.append(f'<g transform="rotate(-8 {hx+14} {by+40})"><rect x="{hx}" y="{by+18}" width="30" height="40" rx="3" fill="#5b2e2a" stroke="{INK}" stroke-width="1.8"/>'
                 f'<rect x="{hx+3}" y="{by+21}" width="24" height="34" fill="none" stroke="{BRASS}" stroke-width="1"/>'
                 f'<line x1="{hx-2}" y1="{by+38}" x2="{hx+32}" y2="{by+38}" stroke="{LEATHER_D}" stroke-width="4"/></g>')
        # pouch left + scroll tube
        g.append(f'<line x1="{-hx-6}" y1="{by+4}" x2="{-hx-14}" y2="{by+78}" stroke="{LEATHER_D}" stroke-width="7" stroke-linecap="round"/>')
        g.append(shape(cr([(-hx+8, by+16), (-hx-22, by+16), (-hx-24, by+44), (-hx-8, by+52), (-hx+8, by+44)]), LEATHER, 1.6))
        g.append(f'<path d="M{-hx+8},{by+16} L{-hx-22},{by+16} L{-hx-8},{by+30} Z" fill="{LEATHER_D}" stroke="{INK}" stroke-width="1"/>')
        if not f:
            # bandolier with satchel on the left hip
            g.append(f'<path d="M58,204 L{-hx+4},{by-6}" stroke="{LEATHER_D}" stroke-width="9"/>')
            for t in (0.35, 0.55):
                x = 58 + t*(-hx+4-58); y = 204 + t*(by-6-204)
                g.append(f'<rect x="{x-6}" y="{y-4}" width="12" height="10" fill="{BRASS}" stroke="{INK}" stroke-width="1"/>')
    else:
        # herb pouch with leaves, vials, bandage roll (right); lamp on a chain (left)
        g.append(shape(cr([(hx-2, by+18), (hx+28, by+18), (hx+30, by+50), (hx+14, by+58), (hx-2, by+50)]), LEATHER, 1.6))
        g.append(sprig(hx+10, by+22, 26, 1))
        for k, col in enumerate(("#b8434a", "#6fae6a")):
            vx = hx - 10 - k*12
            g.append(f'<rect x="{vx}" y="{by+18}" width="9" height="22" rx="3" fill="{col}" stroke="{INK}" stroke-width="1.2"/><rect x="{vx+2}" y="{by+13}" width="5" height="6" fill="#c9a77a" stroke="{INK}" stroke-width="0.8"/>')
        g.append(f'<rect x="{hx+4}" y="{by+60}" width="22" height="14" rx="6" fill="#f2eee4" stroke="{INK}" stroke-width="1.2"/><path d="M{hx+10},{by+60} v14 M{hx+16},{by+60} v14" stroke="#cfc7b4"/>')
        lx = -hx - 6
        g.append(f'<path d="M{lx+8},{by+12} L{lx},{by+46}" stroke="{IRON}" stroke-width="2" stroke-dasharray="3 2"/>')
        g.append(f'<circle cx="{lx}" cy="{by+64}" r="22" fill="#ffd77a" opacity="0.35"/>')
        g.append(shape(poly([(lx-8, by+46), (lx+8, by+46), (lx+12, by+56), (lx+9, by+76), (lx-9, by+76), (lx-12, by+56)]), "#fff3c4", 1.6))
        g.append(f'<path d="M{lx},{by+58} c4,6 4,10 0,12 c-4,-2 -4,-6 0,-12 Z" fill="#f0a030"/>')
        g.append(f'<path d="M{lx-12},{by+56} L{lx+12},{by+56} M{lx-9},{by+76} L{lx+9},{by+76} M{lx},{by+46} L{lx},{by+76}" stroke="{BRASS}" stroke-width="2"/>')
        # prayer beads on the left wrist: seven beads
        wx, wy = -handR[0], handR[1] - 14
        for k in range(7):
            a = math.pi*k/6
            g.append(f'<circle cx="{wx + 13*math.cos(a)}" cy="{wy + 5*math.sin(a)}" r="3" fill="#c9a24a" stroke="{INK}" stroke-width="0.7"/>')
        # Ilmara leaves on the hem corners
        hem = 640 if f else 660
        hw = 46 if f else 56
        g.append(sprig(-hw+8, hem-6, 26, 1) + sprig(hw-8, hem-6, 26, -1))
    g.append(head(sex, healer))
    g.append("</g>")
    return "\n".join(g)

PALS = {
    "mago_f":  dict(robe="#3d4a6b", robe_d="#2b3550", trim="#d9cfb2", cape="#4a5a82", cape_d="#2f3a58"),
    "mago_m":  dict(robe="#5c4636", robe_d="#3f2f24", trim="#d9cfb2", cape="#4f3b2d", cape_d="#35271d"),
    "san_f":   dict(robe="#ece4d0", robe_d="#cfc5ad", trim="#7d9a6c", cape="#8fae7e", cape_d="#5f7d52", stole="#f8f4ea", accent="#7d9a6c"),
    "san_m":   dict(robe="#c8d0d8", robe_d="#a5aeb8", trim="#ece4d0", cape="#7d9a6c", cape_d="#55724a", stole="#f8f4ea", accent="#8fae7e"),
}

FIGS = [
    ("f", "mago", "mago_f", "Maga · Común", [
        (0, 250, "Cristal de foco en cordón"),
        (60, 225, "Capa corta en puntas + capucha caída, broche de latón"),
        (-48, 336, "Cinto ancho de cuero + cordón con borla"),
        (68, 365, "Grimorio atado; bolsa y portarrollos"),
        (42, 470, "Aberturas altas (pierna, o la civil del jugador)"),
        (28, 690, "Botas de caña con hebilla"),
    ]),
    ("m", "mago", "mago_m", "Mago · Común", [
        (0, 250, "Cristal de foco en cordón"),
        (78, 228, "Capa corta en puntas + capucha caída"),
        (20, 280, "Bandolera de cuero con bolsa al costado"),
        (68, 370, "Grimorio atado, bolsa y portarrollos"),
        (12, 520, "Abierta abajo: va la civil del jugador (gris)"),
        (30, 720, "Botas de caña"),
    ]),
    ("f", "sanador", "san_f", "Sanadora · Común", [
        (0, 86, "Vincha de lino con la llama del Templo"),
        (-24, 440, "Estola blanca con las Siete Lámparas en las puntas"),
        (-62, 390, "Farol de aceite colgado de cadena"),
        (64, 360, "Bolsa de hierbas, frascos y venda"),
        (-100, 420, "Cuentas de oración: siete cuentas"),
        (-36, 620, "Hojas de Ilmara cosidas en el ruedo"),
    ]),
    ("m", "sanador", "san_m", "Sanador · Común", [
        (0, 86, "Vincha de lino con la llama del Templo"),
        (0, 470, "Delantal de tela con el símbolo del Templo"),
        (-26, 400, "Estola blanca con las lámparas"),
        (-70, 400, "Farol de aceite colgado"),
        (74, 370, "Hierbas, frascos y venda"),
        (-104, 410, "Cuentas de oración"),
    ]),
]

def build(out_svg):
    Wc, Hc = 1760, 1250
    cxs = [230, 660, 1100, 1530]
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Común de Mago y de Sanador, mujer y hombre</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">BASE (semilla 0) de cada armadura. Misma túnica para las dos clases. Común: lino y lana, cuero, latón; sin oro, sin runas. Sin ropa civil.</text>',
         '<rect x="880" y="96" width="860" height="2" fill="#bdb6aa"/>',
         '<rect x="20" y="96" width="840" height="2" fill="#bdb6aa"/>']
    for (sex, kind, pk, title, labels), cx in zip(FIGS, cxs):
        s.append(f'<text x="{cx}" y="128" font-size="20" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append(figure(sex, kind, cx, 120, PALS[pk]))
        for k, (lx, ly, _) in enumerate(labels, 1):
            s.append(num(cx + lx, 120 + ly, k))
        for k, (_, _, txt) in enumerate(labels, 1):
            y = 925 + k*24
            s.append(num(cx - 175, y - 5, k))
            s.append(f'<text x="{cx - 158}" y="{y}" font-size="14.5" fill="#2a2420">{txt}</text>')
    # emblem inset
    s.append('<rect x="20" y="1110" width="1720" height="128" rx="10" fill="#f7f4ec" stroke="#cfc8ba"/>')
    s.append(emblem(90, 1174, 46, "#b8924a", "#f7f1e1"))
    s.append('<text x="152" y="1152" font-size="17" font-weight="700" fill="#2a2420">Símbolo del Templo de las Siete Lámparas</text>')
    s.append('<text x="152" y="1176" font-size="15" fill="#4a4440">Siete llamas alrededor de la llama de «la que encendió»,</text><text x="152" y="1198" font-size="15" fill="#4a4440">una por virtud (Brazo, Pie, Ojo, Oído, Raíz, Voz, Estrella). Va en lugar de una cruz.</text>')
    s.append(sprig(1010, 1215, 60, 1))
    s.append('<text x="1060" y="1152" font-size="17" font-weight="700" fill="#2a2420">Hoja de Ilmara, «la Savia» (vida)</text>')
    s.append('<text x="1060" y="1176" font-size="15" fill="#4a4440">Ramita de hojas en ruedos y bolsas: el toque de médico.</text>')
    s.append('<text x="1060" y="1200" font-size="15" fill="#4a4440">Por semilla: color, capa con o sin capucha, qué cuelga del cinto, largo y aberturas.</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc

VARS = [
    ("f", "mago", "mago_f", "Maga · semilla 0 (base)", ["Túnica larga, aberturas altas,", "capa en puntas, cinto y grimorio"], {}),
    ("f", "mago", "mago_f2", "Maga · otra semilla", ["Hombros caídos, mangas sueltas,", "corta adelante y larga atrás, corsé"], dict(hem="short_front", neck="off", sleeves="detached", capelet=False, belt="corset", book=False)),
    ("f", "mago", "mago_f3", "Maga · otra semilla", ["Ojo de cerradura en el pecho,", "sin mangas con brazales, faja"], dict(neck="keyhole", sleeves="none", capelet=False, belt="sash")),
    ("f", "mago", "mago_f4", "Maga · otra semilla", ["Escote en V, corta,", "capa en puntas y grimorio"], dict(hem="mini", neck="v")),
    ("f", "sanador", "san_f", "Sanadora · semilla 0 (base)", ["Túnica larga, capa, estola,", "farol, hierbas y cuentas"], {}),
    ("f", "sanador", "san_f2", "Sanadora · otra semilla", ["Hombros caídos, mangas sueltas,", "estola sobre la piel"], dict(neck="off", sleeves="detached", capelet=False)),
    ("f", "sanador", "san_f3", "Sanadora · otra semilla", ["Escote en V, sin mangas,", "corta adelante, brazales"], dict(hem="short_front", neck="v", sleeves="none", capelet=False)),
    ("f", "sanador", "san_f4", "Sanadora · otra semilla", ["Ojo de cerradura, corta,", "mangas campana"], dict(hem="mini", neck="keyhole", capelet=False)),
]
PALS["mago_f2"] = dict(PALS["mago_f"], robe="#5a2f45", robe_d="#3e1f30", trim="#d9cfb2")
PALS["mago_f3"] = dict(PALS["mago_f"], robe="#2f4a3c", robe_d="#20342a", sash="#7a2f2f")
PALS["mago_f4"] = dict(PALS["mago_f"], robe="#2a2a33", robe_d="#1c1c22", cape="#3b3b48", cape_d="#26262e", trim="#b9b2a0")
PALS["san_f2"] = dict(PALS["san_f"], robe="#f2efe6", trim="#8aa3c2")
PALS["san_f3"] = dict(PALS["san_f"], robe="#e6dcc4", trim="#a0745a", accent="#a0745a")
PALS["san_f4"] = dict(PALS["san_f"], robe="#dde6dc", trim="#c7a66a", accent="#c7a66a")

def build_vars(out_svg):
    Wc, Hc = 1760, 1990
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Una sola armadura, otras semillas (mujer)</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">Mismo objeto que la base; la semilla (al craftear o al caer) cambia corte, escote, mangas, largo, cinto y accesorios. Sin ropa civil: lo de abajo lo pone el jugador.</text>']
    for k, (sex, kind, pk, title, lines, var) in enumerate(VARS):
        row, col = divmod(k, 4)
        cx, top = 230 + col*430, 100 + row*940
        s.append(f'<text x="{cx}" y="{top+28}" font-size="19" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append(figure(sex, kind, cx, top + 20, PALS[pk], var))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{top+820+j*22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc

def render(svg, Wc, Hc, out):
    html = svg.replace(".svg", ".html")
    open(html, "w", encoding="utf-8").write(f'<html><body style="margin:0">{open(svg, encoding="utf-8").read()}</body></html>')
    edge = r"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe"
    subprocess.run([edge, "--headless", "--disable-gpu", "--hide-scrollbars", f"--window-size={Wc},{Hc}",
                    f"--screenshot={out}", "file:///" + html.replace("\\", "/")], check=True, timeout=60)
    print("ok", out)

if __name__ == "__main__":
    d = sys.argv[1]
    render(d + "/base.svg", *build(d + "/base.svg"), d + "/base.png")
    render(d + "/variantes.svg", *build_vars(d + "/variantes.svg"), d + "/variantes.png")
