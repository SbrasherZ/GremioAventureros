"""Layout of the sample guild hall, shared by the sketch, the scene and the measuring script.

Metres. X and Y here are the game's X and Z (GuildPlan.Starting(): reception from (-9,-4) to (9,14)); Z is up.
A piece's front is its local -Y: with turn 0 a chair's sitter looks to -Y, with 90 to +X, 180 to +Y, -90 to -X.
"""
import math, os

MODO = os.environ.get("MODO", "lleno")   # "vacio": what a new game gives (building and wall torches); "mostrador": plus the counter the player puts first; "lleno": an example of a hall a player has furnished

X0, X1, Y0, Y1 = -9.0, 9.0, -4.0, 14.0
THICK = 0.5
IX0, IX1, IY0, IY1 = X0 + THICK / 2, X1 - THICK / 2, Y0 + THICK / 2, Y1 - THICK / 2
PITCH = .9   # rise over run of every roof, 42 degrees: a medieval hall's (author, 2026-12-27); the same in GuildHall.RoofPitch
WALL_TOP = 4.4; RIDGE = WALL_TOP + 9 * PITCH
DORMER_X, DORMER_D, DORMER_TOP = (-6.0, 6.0), (4.814, 6.279), 8.167   # south slope: middle, from and to (metres from the ridge, on board edges), ceiling
DORMER_RISE = 1.12
LANTERN_D, HOLE = .628, .44   # the lantern's opening on each side of the ridge; half the gap between two rafters
YC = (Y0 + Y1) / 2
TRUSS_X = (-3.0, 3.0)
POST_Y = (1.0, 9.0)
FIGURE = 1.80
TIMBER, COPING, POST = 0.0145, 0.105, 0.146   # how far the wall's timbers, stone coping and posts stand into the room


def roof(y):
    """Underside of the roof boards."""
    return RIDGE - (RIDGE - WALL_TOP) * abs(y - YC) / (Y1 - YC)


# Wall modules per side: (from, to, kind). Kinds: liso, ventana, puerta, porton, entrada, hogar, tablon.
WALLS = {
    "sur": [(-9, -6, "ventana"), (-6, -3, "ventana"), (-3, -2, "liso"), (-2, 1, "entrada"), (1, 3, "liso"), (3, 6, "ventana"), (6, 9, "ventana")],
    "norte": [(-9, -6, "ventana"), (-6, -3, "liso"), (-3, -2, "liso"), (-2, 1, "puerta"), (1, 3, "liso"), (3, 6, "ventana"), (6, 9, "ventana")],
    "oeste": [(-4, -2, "liso"), (-2, 1, "liso"), (1, 4, "liso"), (4, 7, "ventana"), (7, 11, "hogar"), (11, 14, "ventana")],
    "este": [(-4, -1, "liso"), (-1, 2, "porton"), (2, 5, "liso"), (5, 8, "liso"), (8, 11, "porton"), (11, 14, "liso")],
}

if MODO != "lleno": WALLS["oeste"][4] = (7, 11, "liso")   # the hearth is bought and placed by the player
NIVEL = int(os.environ.get("NIVEL", "3"))   # the counter grows: one queue per level, two bays each; the shop end is always there
BAY, SHOP_BAYS = .938, {1: 2, 2: 2, 3: 3}[NIVEL]
COUNTER_BAYS = 2 * NIVEL + SHOP_BAYS; COUNTER_L = .16 + BAY * COUNTER_BAYS
QUEUE_FIRST, QUEUE_STEP, BODY, PILLAR = 1.45, .90, .28, .33   # as in the game; half a person, half a pillar's base


def lanes(level=None):
    """Middle of each queue from the counter's middle: missions from the left, the shop last."""
    n = level or NIVEL; b = 2 * n + {1: 2, 2: 2, 3: 3}[n]; x0 = -BAY * b / 2; return [x0 + BAY * (2 * i + 1) for i in range(n)] + [x0 + BAY * (2 * n + (b - 2 * n) / 2)]


def room(x, level=None):
    """Free gap between the queues of a counter at x and the pillars."""
    return min(abs(x + l - p) for l in lanes(level) for p in TRUSS_X) - BODY - PILLAR


def place(level=None):
    """Where the counter goes: nearest to the storage door's axis with 20 cm free between every queue and every pillar."""
    return min((i / 20 - .5 for i in range(-40, 41) if room(i / 20 - .5, level) >= .20), key=lambda x: abs(x + .5))


COUNTER = (round(place(), 2), 11.7)
HEARTH_Y = 9.0
BOARD_Y = 4.5
BOARD_W = 3.8

# (piece, x, y, turn in degrees). Chairs come from the tables below.
T_LONG = (-6.15, 3.4)
T_A = (5.6, 3.2)
T_B = (5.7, -1.95)
CHAIR_OUT = 0.74   # chair's middle to the table's middle line, tucked but free to sit
BENCH_OUT = 0.60

FURNITURE = [
    ("mostrador", COUNTER[0], COUNTER[1], 0),
    ("tablon", IX1 - POST, BOARD_Y, -90),
    ("mesa_larga", *T_LONG, 90),
    ("banco", T_LONG[0] - BENCH_OUT, T_LONG[1], 90),
    ("banco", T_LONG[0] + BENCH_OUT + 0.10, T_LONG[1] + 0.06, 87),
    ("mesa", *T_A, 0),
    ("mesa", *T_B, 0),
    ("estanteria", -4.5, IY1 - COPING - 0.19, 0),
    ("estanteria", 2.0, IY1 - COPING - 0.19, 0),
    ("barril", 8.25, 13.2, 0), ("barril", 7.50, 13.3, 40), ("barril", 8.28, 12.45, 75),
    ("barril", -8.15, -3.0, 20),
    ("armero", -4.5, IY0 + COPING + 0.225, 180),
    ("sillon_hogar", -6.30, 10.05, -60), ("sillon_hogar", -6.30, 7.95, -120),
    ("mesita", -6.05, 9.0, 0),
    ("buzon", 2.0, IY0 + COPING + 0.24, 180),
    ("mapa", IX1 - TIMBER, 12.5, -90),
    ("banco", IX0 + 0.42, 2.5, 90),
]


def chairs():
    out = []
    for (cx, cy), wob in ((T_A, (3, -4, 0, 6)), (T_B, (-5, 2, 4, 0))):
        for i, (sx, sy) in enumerate(((-0.42, 1), (0.42, 1), (-0.42, -1), (0.42, -1))):
            turn = (0 if sy > 0 else 180) + wob[i]
            pull = 0.22 if (i == 1 and cy > 0) else 0.0
            out.append(("silla", cx + sx, cy + sy * (CHAIR_OUT + pull), turn))
    return out


def facing(turn):
    a = math.radians(turn)
    return (math.sin(a), -math.cos(a))


ZONES = [
    ("A", "Entrada", -0.5, -2.7, "Umbral de piedra, armero para dejar armas y buzón: se entra y se entiende dónde está uno."),
    ("B", "Nave central", 0.0, 3.2, "Alfombra del gremio entre cuatro pilares tallados: camino libre de 5 m hasta el mostrador."),
    ("C", "Mostrador", -1.0, 11.7, "El corazón del salón: bajo farol y cartel, con el archivo de contratos detrás."),
    ("D", "Tablón de misiones", 7.6, BOARD_Y, "Pared entera de encargos por rango, con 1,2 m libres delante para leer."),
    ("E", "Chimenea", -7.4, 9.0, "Hogar de piedra con el escudo y dos espadas; sillones para veteranos."),
    ("F", "Mesas", 5.6, 1.0, "Una mesa larga para grupos y dos de cuatro; todas las sillas miran a la mesa."),
    ("G", "Rincón de carga", 7.6, 12.9, "Barriles y cajas: lo que entra y sale de las misiones."),
]
