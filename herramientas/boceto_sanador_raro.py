# Sketch sheet: the healer's own Rare cloth set ("de la Custodia"), female base + seeds and male base.
# Reuses the helpers of boceto_comun_mago_sanador.py. Run: python boceto_sanador_raro.py <outdir>
import math, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from boceto_comun_mago_sanador import cr, sym, poly, mirror, shape, emblem, sprig, head, num, render, INK, SKIN, BRASS, IRON

GOLD = "#c9a24a"; GOLD_D = "#9c7a2e"

def flame(x, y, h, col=GOLD):
    w = h * 0.42
    return (f'<path d="M{x},{y - h*0.6} C{x + w},{y - h*0.1} {x + w*0.8},{y + h*0.4} {x},{y + h*0.4} '
            f'C{x - w*0.8},{y + h*0.4} {x - w},{y - h*0.1} {x},{y - h*0.6} Z" fill="{col}" stroke="{INK}" stroke-width="0.6"/>')

BASE = dict(tabard="long", neck="keyhole", sleeves="detached", gloves="short", hang="lantern", stole=False, halfcape=False)

def custodia(sex, cx, cy, pal, v=None):
    v = dict(BASE, **(v or {}))
    f = sex == "f"
    g = [f'<g transform="translate({cx},{cy})">']
    cloth, cloth_d, trim = pal["cloth"], pal["cloth_d"], pal["trim"]
    # back tabard (behind everything below the waist)
    blen = {"long": 700, "knee": 600, "short": 520}[v["tabard"]]
    if f:
        g.append(shape(cr([(-40, 340), (40, 340), (46, blen - 30), (36, blen), (0, blen + 14), (-36, blen), (-46, blen - 30)], t=0.3), cloth_d, 1.8))
    # skin: shoulders, arms, legs
    if f:
        g.append(shape(cr(sym([(12, 176), (58, 198), (56, 260), (40, 300), (0, 300)])), SKIN, 1.5))
        armR = [(50, 198), (64, 204), (100, 330), (108, 440), (92, 442), (82, 335), (56, 262)]
        for L in (armR, mirror(armR)):
            g.append(shape(cr(L), SKIN, 1.5))
        legR = [(54, 400), (52, 470), (36, 570), (40, 640), (25, 740), (8, 740), (10, 640), (8, 570), (4, 470), (2, 420)]
        for L in (legR, mirror(legR)):
            g.append(shape(poly(L), SKIN, 1.5))
        bootR = [(40, 610), (43, 640), (29, 732), (40, 762), (6, 764), (8, 732), (10, 640), (9, 610)]
        handR = (100, 452)
    else:
        bootR = [(46, 610), (48, 650), (34, 742), (48, 772), (6, 774), (8, 742), (10, 650), (10, 610)]
        handR = (104, 442)
    # boots: white leather, gold knee guard and toe
    for L in (bootR, mirror(bootR)):
        s = 1 if L[0][0] > 0 else -1
        g.append(shape(poly(L), "#efe9dc", 1.8))
        top = L[0][1]
        knee = [((L[0][0] + 4*s), top - 22), (L[-1][0] - 2*s, top - 22), (L[-1][0] - 1*s, top + 10), ((L[0][0] + L[-1][0]) / 2, top + 22), (L[0][0] + 2*s, top + 10)]
        g.append(shape(poly(knee), GOLD, 1.5))
        g.append(flame((L[0][0] + L[-1][0]) / 2, top - 2, 10, "#fff3c4"))
        g.append(shape(poly([(L[3][0], L[3][1] - 4), (L[4][0], L[4][1] - 2), (L[4][0], L[4][1]), (L[3][0], L[3][1])]), GOLD, 1.2))
    # hands (gloves)
    glove = "#f6f2ea" if v["gloves"] else SKIN
    for side in (1, -1):
        hx, hy = handR[0]*side, handR[1]
        g.append(f'<ellipse cx="{hx}" cy="{hy+8}" rx="11" ry="15" fill="{glove}" stroke="{INK}" stroke-width="1.5"/>')
        if v["gloves"] == "long":
            g.append(shape(poly([(hx - 12*side, hy - 110), (hx + 8*side, hy - 112), (hx + 10*side, hy), (hx - 10*side, hy)]), glove, 1.4))
            g.append(shape(poly([(hx - 13*side, hy - 112), (hx + 9*side, hy - 114), (hx + 9*side, hy - 104), (hx - 13*side, hy - 102)]), GOLD, 1))
        g.append(f'<path d="M{hx-10},{hy-2} L{hx+10},{hy-2}" stroke="{GOLD}" stroke-width="3"/>')
    if f:
        # under-skirt (legs piece): short pleated, gold hem; nothing under it shows
        us = [(-58, 392), (58, 392), (66, 470), (-66, 470)]
        g.append(shape(poly(us), "#f6f2ea", 1.6))
        for x in range(-50, 60, 14):
            g.append(f'<path d="M{x*0.9},396 L{x*1.08},468" stroke="#d8d0bf" stroke-width="1.4"/>')
        g.append(shape(poly([(-66, 462), (66, 462), (66, 470), (-66, 470)]), GOLD, 1))
        # bodice
        if v["neck"] == "off":
            top = [(10, 232), (56, 224)]
        elif v["sleeves"] == "detached" or v["sleeves"] == "none":
            top = [(16, 168), (36, 190), (46, 214)]
        else:
            top = [(16, 168), (58, 198)]
        body = top + [(54, 248), (56, 282), (41, 326), (52, 370), (58, 398)]
        g.append(shape(cr(sym(body)), cloth, 2))
        g.append(f'<path d="M-44,262 Q-24,292 -4,270 M44,262 Q24,292 4,270" stroke="{cloth_d}" stroke-width="2" fill="none"/>')
        if v["neck"] == "keyhole":
            g.append(shape("M0,226 C16,246 15,280 0,294 C-15,280 -16,246 0,226 Z", SKIN, 1.5))
            g.append('<path d="M0,226 C16,246 15,280 0,294 C-15,280 -16,246 0,226 Z" fill="none" stroke="%s" stroke-width="3"/>' % GOLD)
            g.append('<path d="M-5,268 Q-9,280 -2,290 M5,268 Q9,280 2,290" stroke="#c9a89a" stroke-width="1.3" fill="none"/>')
        elif v["neck"] == "v":
            g.append(shape("M-18,172 L18,172 L0,280 Z", SKIN, 1.5))
            g.append(f'<path d="M-18,172 L0,280 L18,172" stroke="{GOLD}" stroke-width="3.5" fill="none"/>')
        elif v["neck"] == "off":
            g.append(f'<path d="{cr([(-56, 224), (-30, 236), (0, 246), (30, 236), (56, 224)], closed=False)}" stroke="{GOLD}" stroke-width="4" fill="none"/>')
        if v["neck"] in ("keyhole", "v"):
            # high mandarin collar band
            g.append(shape(poly([(-17, 160), (17, 160), (18, 176), (-18, 176)]), trim, 1.4))
        waist_y, waist_w = 326, 42
    else:
        bodyR = [(18, 166), (72, 200), (64, 255), (63, 300), (55, 332), (60, 400), (66, 560), (70, 690)]
        g.append(shape(cr(sym(bodyR)), cloth, 2))
        g.append(shape(poly([(-20, 160), (20, 160), (22, 178), (-22, 178)]), trim, 1.4))
        for xx in (-40, 40):
            g.append(f'<path d="M{xx},440 Q{xx*1.15},560 {xx*1.3},670" stroke="{cloth_d}" stroke-width="2" fill="none"/>')
        g.append(f'<path d="M-70,676 L70,676" stroke="{GOLD}" stroke-width="8"/>')
        waist_y, waist_w = 336, 56
    # sleeves
    if f:
        if v["sleeves"] == "detached":
            slR = [(78, 258), (100, 320), (124, 420), (140, 444), (80, 434), (76, 340), (64, 268)]
        elif v["sleeves"] == "bell":
            slR = [(58, 198), (92, 300), (122, 418), (140, 442), (78, 432), (70, 330), (54, 250)]
        elif v["sleeves"] == "puff":
            slR = [(52, 196), (80, 206), (86, 246), (70, 262), (58, 250)]
        else:
            slR = None
    else:
        slR = [(72, 200), (96, 300), (112, 410), (126, 428), (84, 428), (78, 330), (64, 255)]
    if slR:
        for side in (1, -1):
            pts = [(x*side, y) for x, y in slR]
            g.append(shape(cr(pts), cloth, 2))
            if len(slR) == 7:
                c = slR
                cuff = [(c[3][0]*side, c[3][1]), (c[4][0]*side, c[4][1]), (c[4][0]*side + 2*side, c[4][1]-14), (c[3][0]*side - 6*side, c[3][1]-16)]
                g.append(shape(poly(cuff), GOLD, 1.4))
                g.append(f'<path d="M{(c[0][0]+8)*side},{c[0][1]+30} Q{(c[1][0]+6)*side},{c[1][1]+40} {(c[3][0]-20)*side},{c[3][1]-24}" stroke="{cloth_d}" stroke-width="2" fill="none"/>')
                if v["sleeves"] == "detached":
                    g.append(shape(cr([(c[0][0]*side, c[0][1]-5), (c[6][0]*side, c[6][1]-5), (c[6][0]*side, c[6][1]+7), (c[0][0]*side, c[0][1]+7)], t=0.2), GOLD, 1.2))
            else:
                g.append(f'<path d="M{70*side},{258} Q{80*side},{252} {86*side},{244}" stroke="{GOLD}" stroke-width="3" fill="none"/>')
    if f and v["sleeves"] == "none":
        for side in (1, -1):
            g.append(shape(poly([(66*side, 226), (82*side, 222), (86*side, 238), (70*side, 242)]), GOLD, 1.2))
    # front tabard with the Seven Lamps, gold border
    flen = {"long": 690, "knee": 590, "short": 500}[v["tabard"]]
    tw = 26 if f else 32
    tab = [(-tw, waist_y + 8), (tw, waist_y + 8), (tw + 6, flen - 26), (0, flen), (-tw - 6, flen - 26)]
    g.append(shape(poly(tab), pal["tabard"], 2))
    g.append(f'<path d="M{-tw},{waist_y+8} L{-tw-6},{flen-26} L0,{flen} L{tw+6},{flen-26} L{tw},{waist_y+8}" stroke="{GOLD}" stroke-width="3.5" fill="none"/>')
    g.append(emblem(0, waist_y + 110, 20, GOLD, pal["tabard"]))
    g.append(sprig(-12, flen - 34, 26, 1, pal["leaf"]) + sprig(12, flen - 34, 26, -1, pal["leaf"]))
    # stole
    if v["stole"]:
        for side in (1, -1):
            x0 = 18*side
            yb = 560 if f else 540
            g.append(shape(poly([(x0, 176), (x0 + 12*side, 180), (x0 + 16*side, yb), (x0 - 2*side, yb)]), pal["stole"], 1.5))
            g.append(f'<path d="M{x0+7*side},186 L{x0+9*side},{yb-6}" stroke="{GOLD}" stroke-width="1.5" stroke-dasharray="5 5"/>')
    # half cape over one shoulder (seed)
    if v["halfcape"]:
        g.append(shape(cr([(10, 176), (60, 192), (84, 260), (90, 380), (60, 420), (48, 300), (30, 230)], t=0.35), pal["stole"], 2))
        g.append(f'<path d="M90,380 L60,420" stroke="{GOLD}" stroke-width="4"/>')
    # collar of the Seven Lamps (gold half-moon over the collarbones, seven flames hanging)
    cw = 1.0 if f else 1.18
    g.append(shape(cr([(-44*cw, 186), (0, 176), (44*cw, 186), (40*cw, 198), (0, 196), (-40*cw, 198)], t=0.3), GOLD, 1.5))
    for i in range(7):
        a = math.pi * (0.2 + 0.6 * i / 6)
        x, y = -math.cos(a) * 40 * cw, 196 + math.sin(a) * 12
        g.append(f'<line x1="{x}" y1="{y}" x2="{x}" y2="{y+8}" stroke="{GOLD_D}" stroke-width="1.2"/>')
        g.append(flame(x, y + 14, 9, "#fff3c4"))
    # corselet: white leather with gold filigree (no front lacing, unlike the Witch)
    by = waist_y
    g.append(shape(poly([(-waist_w - 3, by - 34), (waist_w + 3, by - 34), (waist_w + 6, by + 14), (-waist_w - 6, by + 14)]), pal["corselet"], 1.8))
    g.append(f'<path d="M{-waist_w},{by-30} Q0,{by-14} {waist_w},{by-30} M{-waist_w-4},{by+10} Q0,{by-4} {waist_w+4},{by+10}" stroke="{GOLD}" stroke-width="2.2" fill="none"/>')
    g.append(flame(0, by - 8, 16, GOLD))
    # hangings: brass lantern or censer on a chain (left), prayer book on a chain (right)
    hx = waist_w + 10
    lx = -hx - 4
    if v["hang"] in ("lantern", "censer"):
        g.append(f'<path d="M{lx+10},{by+8} L{lx},{by+48}" stroke="{GOLD_D}" stroke-width="2" stroke-dasharray="3 2"/>')
        g.append(f'<circle cx="{lx}" cy="{by+66}" r="22" fill="#ffd77a" opacity="0.35"/>')
        if v["hang"] == "lantern":
            g.append(shape(poly([(lx-8, by+48), (lx+8, by+48), (lx+12, by+58), (lx+9, by+78), (lx-9, by+78), (lx-12, by+58)]), "#fff3c4", 1.6))
            g.append(f'<path d="M{lx-12},{by+58} L{lx+12},{by+58} M{lx-9},{by+78} L{lx+9},{by+78} M{lx},{by+48} L{lx},{by+78}" stroke="{GOLD}" stroke-width="2"/>')
        else:
            g.append(f'<circle cx="{lx}" cy="{by+64}" r="12" fill="{GOLD}" stroke="{INK}" stroke-width="1.5"/>')
            g.append(f'<path d="M{lx-6},{by+60} h12 M{lx-8},{by+66} h16" stroke="{INK}" stroke-width="1.2"/>')
            g.append(f'<path d="M{lx},{by+52} q-10,-30 6,-50" stroke="#cfc7b4" stroke-width="3" fill="none" opacity="0.7"/>')
    g.append(f'<path d="M{hx-6},{by+8} L{hx+6},{by+30}" stroke="{GOLD_D}" stroke-width="2" stroke-dasharray="3 2"/>')
    g.append(f'<g transform="rotate(-8 {hx+12} {by+48})"><rect x="{hx-2}" y="{by+30}" width="26" height="34" rx="3" fill="{pal["book"]}" stroke="{INK}" stroke-width="1.6"/>'
             f'<rect x="{hx+1}" y="{by+33}" width="20" height="28" fill="none" stroke="{GOLD}" stroke-width="1.2"/></g>')
    g.append(flame(hx + 11, by + 47, 10, GOLD))
    # prayer beads on the left wrist
    wx, wy = -handR[0], handR[1] - 16
    for k in range(7):
        a = math.pi * k / 6
        g.append(f'<circle cx="{wx + 13*math.cos(a)}" cy="{wy + 5*math.sin(a)}" r="3" fill="{GOLD}" stroke="{INK}" stroke-width="0.7"/>')
    g.append(head(sex, False))
    g.append("</g>")
    return "\n".join(g)

PALS = {
    "oro":    dict(cloth="#f4f0e6", cloth_d="#d6cdb9", trim="#f4f0e6", tabard="#f8f5ee", stole="#f8f5ee", corselet="#ece4d2", leaf="#6f8f5a", book="#7a2f2f"),
    "cielo":  dict(cloth="#eef1f4", cloth_d="#c4ccd6", trim="#eef1f4", tabard="#8fa8c8", stole="#f8f5ee", corselet="#e3e8ee", leaf="#f8f5ee", book="#3a4f73"),
    "salvia": dict(cloth="#ece6d4", cloth_d="#cbc2a8", trim="#ece6d4", tabard="#8fae7e", stole="#f8f5ee", corselet="#e6dcc4", leaf="#f8f5ee", book="#5b4636"),
    "vino":   dict(cloth="#f4f0e6", cloth_d="#d6cdb9", trim="#f4f0e6", tabard="#7a2f3a", stole="#7a2f3a", corselet="#ece4d2", leaf="#f8f5ee", book="#2a2a33"),
}

FIGS = [
    ("f", "oro", "Sanadora · Rara · semilla 0 (base)", {},
     ["Vestido blanco de cuello alto con gota en el pecho,", "mangas sueltas, tabardo largo adelante y atrás,", "costados abiertos, faldita plisada, farol"]),
    ("f", "cielo", "otra semilla", dict(tabard="knee", neck="v", sleeves="puff", gloves="long", hang="censer"),
     ["Escote en V moderado, mangas globo,", "guantes largos, tabardo a la rodilla,", "incensario"]),
    ("f", "salvia", "otra semilla", dict(neck="off", sleeves="bell", stole=True),
     ["Hombros caídos, mangas campana,", "estola larga, tabardo largo"]),
    ("f", "vino", "otra semilla", dict(tabard="short", sleeves="none", gloves="long", halfcape=True),
     ["Sin mangas con brazaletes, media capa", "en un hombro, tabardo corto,", "guantes largos"]),
    ("m", "oro", "Sanador · Raro · base", dict(stole=True),
     ["Hábito largo cerrado, cuello alto,", "tabardo, estola y collar de lámparas;", "sin fan service"]),
]

def build(out_svg):
    Wc, Hc = 2150, 1280
    s = [f'<svg xmlns="http://www.w3.org/2000/svg" width="{Wc}" height="{Hc}" viewBox="0 0 {Wc} {Hc}" font-family="Segoe UI, Arial">',
         f'<rect width="{Wc}" height="{Hc}" fill="#eceae4"/>',
         '<text x="30" y="44" font-size="28" font-weight="700" fill="#2a2420">Boceto · Sanador Raro «de la Custodia» (la Bruja del Sanador)</text>',
         '<text x="30" y="72" font-size="16" fill="#4a4440">Blanco y oro del Templo de las Siete Lámparas. Base (semilla 0) + semillas de forma y accesorios. Sin ropa civil: la faldita plisada es parte de la armadura (pieza de piernas).</text>']
    for k, (sex, pk, title, var, lines) in enumerate(FIGS):
        cx = 220 + k * 420 + (40 if sex == "m" else 0)
        s.append(f'<text x="{cx}" y="128" font-size="19" font-weight="700" text-anchor="middle" fill="#2a2420">{title}</text>')
        s.append(custodia(sex, cx, 120, PALS[pk], var))
        for j, t in enumerate(lines):
            s.append(f'<text x="{cx}" y="{935 + j*22}" font-size="15" text-anchor="middle" fill="#2a2420">{t}</text>')
    s.append('<rect x="1712" y="96" width="2" height="900" fill="#bdb6aa"/>')
    # comparison strip
    s.append('<rect x="20" y="1030" width="2110" height="230" rx="10" fill="#f7f4ec" stroke="#cfc8ba"/>')
    rows = [
        ("Común (ya hecha, de la maga):", "túnica larga de lana azul o color, capa corta en puntas, cinto de cuero, botas marrones. Lino, lana, cuero, latón; sin oro."),
        ("Bruja (Rara de la maga):", "oscura (violeta y negro), corsé con cordón al frente, mangas globo, guantes negros, falda corta en picos, botas negras altas, sombrero."),
        ("Custodia (Rara del sanador, esta):", "clara (blanco hueso y oro), cuello alto, gota en el pecho, tabardos que cuelgan adelante y atrás con las Siete Lámparas, costados abiertos,"),
        ("", "collar de oro con siete llamitas, corselete blanco sin cordón, botas blancas con rodillera dorada, farol o incensario. Lino y seda 2K, cuero blanco, oro."),
        ("Semillas (8, mujer):", "largo del tabardo, escote (gota, V, hombros caídos), mangas (sueltas, globo, campana, sin), guantes, estola, media capa, farol/incensario/libro, 4 colores."),
    ]
    for j, (a, b) in enumerate(rows):
        y = 1066 + j * 40
        s.append(f'<text x="44" y="{y}" font-size="16" font-weight="700" fill="#2a2420">{a}</text>')
        s.append(f'<text x="440" y="{y}" font-size="16" fill="#2a2420">{b}</text>')
    s.append('</svg>')
    open(out_svg, "w", encoding="utf-8").write("\n".join(s))
    return Wc, Hc

if __name__ == "__main__":
    d = sys.argv[1]
    render(d + "/sanador_raro.svg", *build(d + "/sanador_raro.svg"), d + "/sanador_raro.png")
